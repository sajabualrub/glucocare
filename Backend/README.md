# GlucoCare backend (Supabase)

Nothing here is deployed yet: the app runs fully offline until you create a Supabase project and
put its **URL and anon key** in the app config. The app never shows "connected" unless a real
request succeeded.

## Contents

- `supabase/migrations/20261101000000_glucocare_schema.sql`: tables, triggers, functions and
  Row Level Security policies.
- `supabase/tests/rls_test.sql`: pgTAP tests for the RLS rules (patients, linked/unlinked
  clinicians, revocation, expiry, audit).

## Data model (short)

| Table | Owner / writer | Clinician access |
|---|---|---|
| profiles | the user (name, unit only) | read if linked |
| glucose_readings, medications, medication_doses, meals, meal_items, activities | the patient | read only, active link with matching scope (`glucose`, `meds`, `meals`, `activity`), before expiry |
| care_team | the clinician (directory details); `verified` set by an admin | — |
| care_links | patient creates (pending) and revokes; clinician activates via `accept_care_link()` | sees own links |
| consents | patient (versioned, text hash, timestamped, revocable, never deleted) | reads consents of own links |
| clinical_notes, appointments | linked clinician writes | patient reads |
| audit_log | only via `write_audit()` (security definer) | patient/actor read their rows |

Health tables use `client_id` (the app's local id) + `user_id` as the sync key, `updated_at` for
last-write-wins and `deleted_at` for deletions.

## Setup

1. Create a project at https://supabase.com (choose a region that fits your data-protection needs).
2. Install the CLI: https://supabase.com/docs/guides/cli
3. From this `Backend` folder:
   ```bash
   supabase link --project-ref <your-project-ref>
   supabase db push            # applies supabase/migrations
   supabase test db            # runs supabase/tests (needs a local stack: supabase start)
   ```
4. Authentication → Providers: enable **Email**; set "Confirm email" as you prefer.
5. In Unity: duplicate `Assets/GlucoCare/Config/CloudConfig.example.asset` style values into
   `Assets/GlucoCare/Resources/CloudConfig.asset` (git-ignored) and fill **Project URL** and
   **anon key** only (Project Settings → API).

## Security rules

- **Never** put the `service_role` key in the app, the repo or any client. It bypasses RLS.
- Clinician accounts are promoted (`profiles.role = 'clinician'`, `care_team.verified = true`) by an
  administrator after checking credentials, using the SQL editor; clients cannot do this.
- Consent wording (`consent_version`, `consent_text_sha256`) must be reviewed by legal before launch.

## Not done yet (needs a project)

- The migration and the RLS tests have **not been executed** against a database from this machine.
- No storage buckets, edge functions or email templates are configured.
