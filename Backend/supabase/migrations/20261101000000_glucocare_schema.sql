-- GlucoCare schema (Supabase / Postgres 15+).
-- Every table has Row Level Security enabled. Patients own their health rows; clinicians can only
-- READ a patient's rows while an ACTIVE, unexpired care link grants the matching scope, and can
-- only WRITE clinical notes and appointments for linked patients. Audit rows are written only by a
-- SECURITY DEFINER function. The service_role key bypasses RLS: keep it on servers only, never in apps.

create extension if not exists pgcrypto;

-- ---------------------------------------------------------------- helpers

create or replace function public.touch_updated_at() returns trigger
language plpgsql as $$
begin
  new.updated_at := now();
  return new;
end $$;

-- ---------------------------------------------------------------- profiles

create table public.profiles (
  id             uuid primary key references auth.users (id) on delete cascade,
  role           text not null default 'patient' check (role in ('patient', 'clinician')),
  display_name   text not null default '',
  preferred_unit text not null default 'mg/dL' check (preferred_unit in ('mg/dL', 'mmol/L')),
  created_at     timestamptz not null default now(),
  updated_at     timestamptz not null default now()
);

-- Profile row created for every new auth user (role is always 'patient' here; clinician accounts are
-- promoted by an administrator after verification, never by the client).
create or replace function public.handle_new_user() returns trigger
language plpgsql security definer set search_path = public as $$
begin
  insert into public.profiles (id, display_name)
  values (new.id, coalesce(new.raw_user_meta_data ->> 'display_name', ''));
  return new;
end $$;

create trigger on_auth_user_created after insert on auth.users
  for each row execute function public.handle_new_user();

-- ---------------------------------------------------------------- care team

create table public.care_team (
  id           uuid primary key references auth.users (id) on delete cascade,
  display_name text not null,
  specialty    text,
  clinic       text,
  invite_code  text unique not null default upper(substr(encode(gen_random_bytes(6), 'hex'), 1, 8)),
  verified     boolean not null default false,
  created_at   timestamptz not null default now(),
  updated_at   timestamptz not null default now()
);

create table public.care_links (
  id            uuid primary key default gen_random_uuid(),
  patient_id    uuid not null references auth.users (id) on delete cascade,
  clinician_id  uuid references auth.users (id) on delete set null,   -- null until the invite is matched
  invite_email  text,
  invite_code   text,
  status        text not null default 'pending' check (status in ('pending', 'active', 'revoked')),
  scopes        text[] not null default '{}'
                check (scopes <@ array['glucose', 'meds', 'meals', 'activity', 'reports']::text[]),
  expires_at    timestamptz,
  created_at    timestamptz not null default now(),
  activated_at  timestamptz,
  revoked_at    timestamptz,
  updated_at    timestamptz not null default now(),
  check (invite_email is not null or invite_code is not null or clinician_id is not null)
);
create index care_links_clinician on public.care_links (clinician_id) where status = 'active';
create index care_links_patient on public.care_links (patient_id);

-- True when the CURRENT user is a clinician with an active, unexpired link to `patient`
-- covering `scope` (null scope = any scope). SECURITY DEFINER so policies can call it without
-- granting clinicians direct access to care_links rows of other clinicians.
create or replace function public.clinician_can_read(patient uuid, scope text) returns boolean
language sql stable security definer set search_path = public as $$
  select exists (
    select 1 from public.care_links l
    where l.patient_id = patient
      and l.clinician_id = auth.uid()
      and l.status = 'active'
      and (l.expires_at is null or l.expires_at > now())
      and (scope is null or scope = any (l.scopes))
  );
$$;

create table public.consents (
  id              uuid primary key default gen_random_uuid(),
  patient_id      uuid not null default auth.uid() references auth.users (id) on delete cascade,
  care_link_id    uuid references public.care_links (id) on delete set null,
  consent_version text not null,           -- version of the consent text the patient saw
  consent_text_sha256 text not null,       -- hash of that exact text (proof of what was agreed)
  scopes          text[] not null,
  granted_at      timestamptz not null default now(),
  expires_at      timestamptz,
  revoked_at      timestamptz              -- set to revoke; rows are never deleted (history)
);

-- ---------------------------------------------------------------- health records (patient-owned)
-- client_id = the app's local id; (user_id, client_id) is the sync key. deleted_at = soft delete
-- so deletions sync across devices. updated_at drives last-write-wins in the client.

create table public.glucose_readings (
  id          uuid primary key default gen_random_uuid(),
  user_id     uuid not null default auth.uid() references auth.users (id) on delete cascade,
  client_id   text not null,
  value       numeric(6,2) not null check (value > 0),
  unit        text not null check (unit in ('mg/dL', 'mmol/L')),
  measured_at timestamptz not null,
  context     text not null default 'other',
  note        text,
  created_at  timestamptz not null default now(),
  updated_at  timestamptz not null default now(),
  deleted_at  timestamptz,
  unique (user_id, client_id)
);

create table public.medications (
  id            uuid primary key default gen_random_uuid(),
  user_id       uuid not null default auth.uid() references auth.users (id) on delete cascade,
  client_id     text not null,
  name          text not null,
  strength      text,
  form          text not null default 'tablet',
  dose_note     text,                      -- free text "as prescribed"; never computed
  instructions  text,
  prescribed_by text,
  schedule      jsonb not null default '{}'::jsonb,   -- times, days, start/end, reminders
  paused        boolean not null default false,
  created_at    timestamptz not null default now(),
  updated_at    timestamptz not null default now(),
  deleted_at    timestamptz,
  unique (user_id, client_id)
);

create table public.medication_doses (
  id             uuid primary key default gen_random_uuid(),
  user_id        uuid not null default auth.uid() references auth.users (id) on delete cascade,
  client_id      text not null,            -- the app's dose id (medication id + scheduled time)
  medication_client_id text not null,
  medication_name text not null,
  scheduled_at   timestamptz not null,
  status         text not null check (status in ('taken', 'skipped')),
  recorded_at    timestamptz not null,
  skip_reason    text,
  created_at     timestamptz not null default now(),
  updated_at     timestamptz not null default now(),
  deleted_at     timestamptz,
  unique (user_id, client_id)
);

create table public.meals (
  id         uuid primary key default gen_random_uuid(),
  user_id    uuid not null default auth.uid() references auth.users (id) on delete cascade,
  client_id  text not null,                -- day + meal type
  day        date not null,
  meal_type  text not null check (meal_type in ('breakfast', 'lunch', 'dinner', 'snack')),
  note       text,
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now(),
  deleted_at timestamptz,
  unique (user_id, client_id)
);

create table public.meal_items (
  id            uuid primary key default gen_random_uuid(),
  user_id       uuid not null default auth.uid() references auth.users (id) on delete cascade,
  client_id     text not null,
  meal_client_id text not null,
  food_id       text,                       -- bundled food database id; null for quick add
  name_en       text not null,
  name_ar       text,
  portion_label text,
  quantity      numeric(6,2) not null default 1,
  grams         numeric(8,2),
  carbs_g       numeric(7,2) not null check (carbs_g >= 0),   -- estimate
  logged_at     timestamptz not null,
  created_at    timestamptz not null default now(),
  updated_at    timestamptz not null default now(),
  deleted_at    timestamptz,
  unique (user_id, client_id)
);

create table public.activities (
  id         uuid primary key default gen_random_uuid(),
  user_id    uuid not null default auth.uid() references auth.users (id) on delete cascade,
  client_id  text not null,
  kind       text not null,
  started_at timestamptz not null,
  minutes    int not null check (minutes > 0 and minutes <= 1440),
  steps      int check (steps >= 0),
  note       text,
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now(),
  deleted_at timestamptz,
  unique (user_id, client_id)
);

-- ---------------------------------------------------------------- clinician-authored

create table public.clinical_notes (
  id           uuid primary key default gen_random_uuid(),
  patient_id   uuid not null references auth.users (id) on delete cascade,
  clinician_id uuid not null default auth.uid() references auth.users (id),
  body         text not null,
  created_at   timestamptz not null default now(),
  updated_at   timestamptz not null default now()
);

create table public.appointments (
  id           uuid primary key default gen_random_uuid(),
  patient_id   uuid not null references auth.users (id) on delete cascade,
  clinician_id uuid not null default auth.uid() references auth.users (id),
  starts_at    timestamptz not null,
  location     text,
  note         text,
  status       text not null default 'scheduled' check (status in ('scheduled', 'cancelled', 'completed')),
  created_at   timestamptz not null default now(),
  updated_at   timestamptz not null default now()
);

-- ---------------------------------------------------------------- audit

create table public.audit_log (
  id          bigint generated always as identity primary key,
  actor_id    uuid,
  patient_id  uuid,
  action      text not null,
  target      text,
  target_id   text,
  details     jsonb not null default '{}'::jsonb,
  at          timestamptz not null default now()
);

-- The only way to write audit rows: actor is always the caller, never client-supplied.
create or replace function public.write_audit(p_action text, p_target text, p_target_id text,
                                              p_patient uuid, p_details jsonb default '{}'::jsonb)
returns void language plpgsql security definer set search_path = public as $$
begin
  if auth.uid() is null then raise exception 'not authenticated'; end if;
  insert into public.audit_log (actor_id, patient_id, action, target, target_id, details)
  values (auth.uid(), p_patient, p_action, p_target, p_target_id, coalesce(p_details, '{}'::jsonb));
end $$;

-- Clinician accepts an invite addressed to their code or email (the only way a link becomes active).
create or replace function public.accept_care_link(p_link uuid) returns void
language plpgsql security definer set search_path = public as $$
declare me public.care_team%rowtype; my_email text;
begin
  select * into me from public.care_team where id = auth.uid() and verified;
  if not found then raise exception 'only verified clinicians can accept'; end if;
  select email into my_email from auth.users where id = auth.uid();
  update public.care_links
     set clinician_id = auth.uid(), status = 'active', activated_at = now()
   where id = p_link and status = 'pending'
     and (invite_code = me.invite_code or lower(invite_email) = lower(my_email) or clinician_id = auth.uid());
  if not found then raise exception 'invite not found or not addressed to you'; end if;
  perform public.write_audit('care_link.accepted', 'care_links', p_link::text,
                             (select patient_id from public.care_links where id = p_link));
end $$;

-- ---------------------------------------------------------------- updated_at triggers

do $$
declare t text;
begin
  foreach t in array array['profiles','care_team','care_links','glucose_readings','medications','medication_doses',
                           'meals','meal_items','activities','clinical_notes','appointments'] loop
    execute format('create trigger touch_%1$s before update on public.%1$I for each row execute function public.touch_updated_at()', t);
  end loop;
end $$;

-- ---------------------------------------------------------------- RLS

alter table public.profiles          enable row level security;
alter table public.care_team         enable row level security;
alter table public.care_links        enable row level security;
alter table public.consents          enable row level security;
alter table public.glucose_readings  enable row level security;
alter table public.medications       enable row level security;
alter table public.medication_doses  enable row level security;
alter table public.meals             enable row level security;
alter table public.meal_items        enable row level security;
alter table public.activities        enable row level security;
alter table public.clinical_notes    enable row level security;
alter table public.appointments      enable row level security;
alter table public.audit_log         enable row level security;

-- profiles: own row; a linked clinician may read the patient's profile (name, unit).
create policy profiles_self_select on public.profiles for select using (id = auth.uid() or public.clinician_can_read(id, null));
create policy profiles_self_update on public.profiles for update using (id = auth.uid()) with check (id = auth.uid());
-- Column privileges: users may edit only their name and unit (never their role).
revoke insert, update on public.profiles from anon, authenticated;
grant update (display_name, preferred_unit) on public.profiles to authenticated;

-- care_team: clinician manages own row; patients see clinicians they are linked to.
create policy care_team_self on public.care_team for all using (id = auth.uid()) with check (id = auth.uid());
-- Clinicians edit their directory details only; `verified` and `invite_code` are set by administrators.
revoke insert, update on public.care_team from anon, authenticated;
grant insert (id, display_name, specialty, clinic) on public.care_team to authenticated;
grant update (display_name, specialty, clinic) on public.care_team to authenticated;
create policy care_team_linked_read on public.care_team for select using (
  exists (select 1 from public.care_links l where l.clinician_id = care_team.id and l.patient_id = auth.uid()));

-- care_links: patients create pending invites and may revoke; clinicians see links addressed to them.
create policy care_links_patient_select on public.care_links for select using (patient_id = auth.uid());
create policy care_links_patient_insert on public.care_links for insert
  with check (patient_id = auth.uid() and status = 'pending' and activated_at is null);
create policy care_links_patient_revoke on public.care_links for update using (patient_id = auth.uid())
  with check (patient_id = auth.uid() and status in ('pending', 'revoked'));   -- patients can never self-activate
create policy care_links_clinician_select on public.care_links for select using (clinician_id = auth.uid());

-- consents: patient-owned history; no deletes (no delete policy); the linked clinician may read.
create policy consents_patient_select on public.consents for select using (patient_id = auth.uid());
create policy consents_patient_insert on public.consents for insert with check (patient_id = auth.uid());
create policy consents_patient_revoke on public.consents for update using (patient_id = auth.uid()) with check (patient_id = auth.uid());
create policy consents_clinician_select on public.consents for select using (
  exists (select 1 from public.care_links l where l.id = consents.care_link_id and l.clinician_id = auth.uid()));

-- health tables: owner full access; linked clinician read-only for the matching scope.
do $$
declare r record;
begin
  for r in select * from (values ('glucose_readings','glucose'), ('medications','meds'), ('medication_doses','meds'),
                                 ('meals','meals'), ('meal_items','meals'), ('activities','activity')) as v(tbl, scope) loop
    execute format('create policy %1$s_owner on public.%1$I for all using (user_id = auth.uid()) with check (user_id = auth.uid())', r.tbl);
    execute format('create policy %1$s_clinician_read on public.%1$I for select using (public.clinician_can_read(user_id, %2$L))', r.tbl, r.scope);
  end loop;
end $$;

-- clinical notes / appointments: written only by a linked clinician; readable by the patient.
create policy notes_clinician_all on public.clinical_notes for all
  using (clinician_id = auth.uid() and public.clinician_can_read(patient_id, null))
  with check (clinician_id = auth.uid() and public.clinician_can_read(patient_id, null));
create policy notes_patient_read on public.clinical_notes for select using (patient_id = auth.uid());

create policy appointments_clinician_all on public.appointments for all
  using (clinician_id = auth.uid() and public.clinician_can_read(patient_id, null))
  with check (clinician_id = auth.uid() and public.clinician_can_read(patient_id, null));
create policy appointments_patient_read on public.appointments for select using (patient_id = auth.uid());

-- audit: readable by the patient it concerns and by the actor; no insert/update/delete policies,
-- so rows can only be written through write_audit().
create policy audit_read on public.audit_log for select using (patient_id = auth.uid() or actor_id = auth.uid());
revoke insert, update, delete on public.audit_log from anon, authenticated;

-- Functions: callable by signed-in users only.
revoke all on function public.write_audit(text, text, text, uuid, jsonb) from public, anon;
grant execute on function public.write_audit(text, text, text, uuid, jsonb) to authenticated;
revoke all on function public.accept_care_link(uuid) from public, anon;
grant execute on function public.accept_care_link(uuid) to authenticated;
revoke all on function public.clinician_can_read(uuid, text) from public, anon;
grant execute on function public.clinician_can_read(uuid, text) to authenticated;
