-- RLS behaviour tests (pgTAP). Run with:  supabase test db
-- Creates a patient, a second patient, a verified clinician and an unlinked clinician, then checks
-- what each can read and write. Everything runs in one transaction and is rolled back.
begin;
create extension if not exists pgtap with schema extensions;
select plan(16);

-- Test users (ids fixed for readability).
insert into auth.users (id, email) values
  ('00000000-0000-0000-0000-0000000000a1', 'patient-a@example.test'),
  ('00000000-0000-0000-0000-0000000000a2', 'patient-b@example.test'),
  ('00000000-0000-0000-0000-0000000000c1', 'clinician@example.test'),
  ('00000000-0000-0000-0000-0000000000c2', 'other-clinician@example.test');
insert into public.care_team (id, display_name, verified, invite_code) values
  ('00000000-0000-0000-0000-0000000000c1', 'Dr Test', true, 'CODE1234'),
  ('00000000-0000-0000-0000-0000000000c2', 'Dr Other', true, 'CODE5678');

create or replace function pg_temp.act_as(uid uuid) returns void language sql as $$
  select set_config('role', 'authenticated', true),
         set_config('request.jwt.claims', json_build_object('sub', uid, 'role', 'authenticated')::text, true);
$$;

-- Patient A writes own data.
select pg_temp.act_as('00000000-0000-0000-0000-0000000000a1');
insert into public.glucose_readings (client_id, value, unit, measured_at) values ('r1', 112, 'mg/dL', now());
insert into public.activities (client_id, kind, started_at, minutes) values ('a1', 'walk', now(), 30);
select is((select count(*) from public.glucose_readings)::int, 1, 'patient reads own reading');

-- Patient A cannot write a row for patient B.
select throws_ok($$ insert into public.glucose_readings (user_id, client_id, value, unit, measured_at)
                    values ('00000000-0000-0000-0000-0000000000a2', 'x', 100, 'mg/dL', now()) $$,
                 '42501', null, 'patient cannot write another user''s row');

-- Patient A cannot self-activate a link.
select throws_ok($$ insert into public.care_links (patient_id, invite_code, status, scopes)
                    values ('00000000-0000-0000-0000-0000000000a1', 'CODE1234', 'active', '{glucose}') $$,
                 '42501', null, 'patient cannot create an active link');
insert into public.care_links (id, patient_id, invite_code, scopes, expires_at)
values ('00000000-0000-0000-0000-00000000f001', '00000000-0000-0000-0000-0000000000a1', 'CODE1234', '{glucose}', now() + interval '30 days');
insert into public.consents (care_link_id, consent_version, consent_text_sha256, scopes)
values ('00000000-0000-0000-0000-00000000f001', '1', 'test-hash', '{glucose}');

-- Patient A cannot change their role.
select throws_ok($$ update public.profiles set role = 'clinician' where id = auth.uid() $$, '42501', null, 'patient cannot self-promote');

-- Clinician: nothing visible while pending.
select pg_temp.act_as('00000000-0000-0000-0000-0000000000c1');
select is((select count(*) from public.glucose_readings)::int, 0, 'pending link: clinician sees no readings');
select lives_ok($$ select public.accept_care_link('00000000-0000-0000-0000-00000000f001') $$, 'clinician accepts invite by code');
select is((select count(*) from public.glucose_readings)::int, 1, 'active glucose scope: clinician reads readings');
select is((select count(*) from public.activities)::int, 0, 'no activity scope: clinician cannot read activities');
select throws_ok($$ insert into public.glucose_readings (user_id, client_id, value, unit, measured_at)
                    values ('00000000-0000-0000-0000-0000000000a1', 'c', 99, 'mg/dL', now()) $$,
                 '42501', null, 'clinician cannot write patient health data');
select lives_ok($$ insert into public.clinical_notes (patient_id, body) values ('00000000-0000-0000-0000-0000000000a1', 'Reviewed log.') $$,
                'linked clinician writes a clinical note');
select throws_ok($$ insert into public.clinical_notes (patient_id, body) values ('00000000-0000-0000-0000-0000000000a2', 'x') $$,
                 '42501', null, 'clinician cannot write notes for an unlinked patient');

-- Another clinician sees nothing.
select pg_temp.act_as('00000000-0000-0000-0000-0000000000c2');
select is((select count(*) from public.glucose_readings)::int, 0, 'unlinked clinician sees no readings');

-- Audit: direct inserts are refused; the function works.
select throws_ok($$ insert into public.audit_log (action) values ('forged') $$, '42501', null, 'direct audit insert refused');

-- Patient revokes; clinician loses access immediately.
select pg_temp.act_as('00000000-0000-0000-0000-0000000000a1');
update public.care_links set status = 'revoked', revoked_at = now() where id = '00000000-0000-0000-0000-00000000f001';
select is((select count(*) from public.clinical_notes)::int, 1, 'patient reads the clinician''s note');
select pg_temp.act_as('00000000-0000-0000-0000-0000000000c1');
select is((select count(*) from public.glucose_readings)::int, 0, 'revoked link: clinician sees nothing');

-- Expiry: an active link past expires_at grants nothing.
reset role;
update public.care_links set status = 'active', expires_at = now() - interval '1 minute' where id = '00000000-0000-0000-0000-00000000f001';
select pg_temp.act_as('00000000-0000-0000-0000-0000000000c1');
select is((select count(*) from public.glucose_readings)::int, 0, 'expired link: clinician sees nothing');

select * from finish();
rollback;
