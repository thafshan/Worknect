# Worknect — Database Schema Design

**Status:** Consolidated draft — pending final review\
**Database:** PostgreSQL 18+\
**ORM:** Entity Framework Core 10\
**Backend:** ASP.NET Core / .NET 10\
**Primary key strategy:** UUID\
**Timestamp strategy:** UTC (`TIMESTAMPTZ`)\
**Architecture:** Modular monolith\
**Document purpose:** Define Worknect's proposed relational database structure, relationships, constraints, indexes, and data-integrity rules before implementing EF Core entities and migrations.

---

## 1. Database design principles

1. PostgreSQL is the authoritative source of Worknect's business data.
2. Use UUID primary keys for application entities.
3. Use foreign keys and database constraints to enforce referential integrity.
4. Store timestamps in UTC using `TIMESTAMPTZ`.
5. Store IANA timezone identifiers separately wherever local-time interpretation matters.
6. Use transactions for operations that must succeed or fail together.
7. Use database constraints for invariants that can be enforced reliably at the database level.
8. Enforce authorization and business rules in the backend; frontend validation is never sufficient.
9. Never store passwords, session tokens, verification tokens, or reset tokens in plaintext.
10. Use JSONB for genuinely flexible data and immutable submission snapshots, not as a replacement for relational tables.
11. PostgreSQL remains the source of truth even if Redis or another cache is introduced.
12. Preserve important business history, especially applications, status transitions, referrals, consent, and audit events.
13. Use soft deletion only where recovery, moderation, or retention requirements justify it.
14. Avoid cascading deletes through important business history.
15. Apply schema changes through reviewed EF Core migrations.
16. Design for international users, multiple currencies, countries, and timezones.
17. Build the initial platform using a zero-cost-first approach without compromising security or data durability.

## 2. Naming conventions and shared rules

| Item | Convention | Example |
|---|---|---|
| Tables | snake_case, plural | `candidate_profiles` |
| Columns | snake_case | `created_at` |
| Primary keys | `id` | `id UUID` |
| Foreign keys | referenced entity + `_id` | `candidate_id` |
| Boolean columns | `is_` or `has_` | `is_active` |
| Timestamps | `_at` | `created_at` |
| Unique constraints | `uq_` | `uq_users_normalized_email` |
| Foreign keys | `fk_` | `fk_jobs_employer_workspaces` |
| Indexes | `ix_` | `ix_jobs_status_published_at` |
| Check constraints | `ck_` | `ck_jobs_salary_range` |

Common columns for applicable mutable tables:

- `id UUID PRIMARY KEY`
- `created_at TIMESTAMPTZ NOT NULL`
- `updated_at TIMESTAMPTZ NOT NULL`

Do not automatically add every common column to join tables or immutable event records.

### 2.1 General database conventions

- Use `NOT NULL` for required values.
- Define defaults explicitly where appropriate.
- Use database-generated UUIDs or application-generated UUIDs consistently.
- Use `ON DELETE RESTRICT` or equivalent restrictive behavior for important business records unless a reviewed policy explicitly permits cascading deletion.
- Use composite unique constraints where uniqueness depends on multiple columns.
- Use check constraints for simple invariants such as positive file sizes and valid salary ranges.
- Use application-level validation for complex rules that depend on multiple records or authorization context.
- Name constraints explicitly so migrations and database errors are understandable.

---

## 3. Identity and authentication module

A Worknect identity represents one person. The same verified email address may be associated with separate Candidate, Referrer, and Employer account contexts.

Signing in once must not merge the permissions or data of those contexts.

### 3.1 `users`

Represents the underlying login identity.

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| email | VARCHAR(320) | Required |
| normalized_email | VARCHAR(320) | Required; normalized for comparison |
| email_verified_at | TIMESTAMPTZ | Nullable until verified |
| phone_number | VARCHAR(30) | Nullable |
| phone_verified_at | TIMESTAMPTZ | Nullable |
| is_active | BOOLEAN | Required; default true |
| is_suspended | BOOLEAN | Required; default false |
| created_at | TIMESTAMPTZ | Required |
| updated_at | TIMESTAMPTZ | Required |
| deleted_at | TIMESTAMPTZ | Nullable; subject to account deletion policy |

Constraints and rules:

- Unique index on `normalized_email`.
- Email verification is required before protected platform features are available.
- Do not use email as the primary key.
- Normalize email consistently in the backend.
- Account suspension and deactivation must be enforced server-side.
- Do not expose internal identity information unnecessarily.

### 3.2 `user_credentials`

Stores authentication credentials separately from profile information.

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| user_id | UUID | FK to users; unique |
| password_hash | TEXT | Nullable for supported passwordless accounts |
| password_changed_at | TIMESTAMPTZ | Nullable |
| created_at | TIMESTAMPTZ | Required |
| updated_at | TIMESTAMPTZ | Required |

Security rules:

- Hash passwords with Argon2id using a maintained implementation.
- Never store plaintext passwords.
- Never log passwords or password hashes.
- Support secure credential replacement and account recovery.
- Password reset should invalidate applicable sessions according to the security policy.

### 3.3 `user_sessions`

Tracks authenticated sessions.

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| user_id | UUID | FK to users |
| session_token_hash | TEXT | Required; unique |
| created_at | TIMESTAMPTZ | Required |
| expires_at | TIMESTAMPTZ | Required |
| last_activity_at | TIMESTAMPTZ | Required |
| revoked_at | TIMESTAMPTZ | Nullable |
| ip_address | INET | Nullable; privacy policy applies |
| user_agent | TEXT | Nullable |

Security rules:

- Store only a cryptographic hash of the session token.
- Use Secure, HttpOnly, and appropriate SameSite cookie settings.
- Apply CSRF protection where required.
- Support session expiration and revocation.
- Never trust a client-provided user ID as proof of identity.
- Do not rely on the active account context as an authentication credential.

### 3.4 `email_verification_tokens`

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| user_id | UUID | FK to users |
| token_hash | TEXT | Required; unique |
| expires_at | TIMESTAMPTZ | Required |
| consumed_at | TIMESTAMPTZ | Nullable |
| created_at | TIMESTAMPTZ | Required |

Verification tokens must be random, single-use, time-limited, and stored as hashes.

### 3.5 `password_reset_tokens`

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| user_id | UUID | FK to users |
| token_hash | TEXT | Required; unique |
| expires_at | TIMESTAMPTZ | Required |
| consumed_at | TIMESTAMPTZ | Nullable |
| created_at | TIMESTAMPTZ | Required |

A successful password reset should consume the token and invalidate applicable existing sessions.

---

## 4. Account contexts and candidate/referrer profiles

A person may create separate Candidate, Referrer, and Employer account contexts using the same verified identity.

The user can switch contexts without signing in again. Each context must remain logically and authoritatively isolated.

### 4.1 `account_contexts`

Represents the personas available to a user.

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| user_id | UUID | FK to users |
| account_type | VARCHAR(30) | Candidate, Referrer, Employer |
| is_active | BOOLEAN | Required; default true |
| created_at | TIMESTAMPTZ | Required |
| updated_at | TIMESTAMPTZ | Required |

Constraints and rules:

- Unique `(user_id, account_type)`.
- One user may have one context of each supported type.
- An Employer context must be associated with the appropriate employer workspace membership.
- Deactivating a context must not automatically delete the underlying user identity.
- A selected context is not authorization by itself.
- Every protected operation must validate the user's actual ownership, membership, role, and access to the requested resource.

### 4.2 `candidate_profiles`

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| account_context_id | UUID | FK to account_contexts; unique |
| full_name | VARCHAR(200) | Required |
| headline | VARCHAR(250) | Nullable |
| professional_summary | TEXT | Nullable |
| current_location | VARCHAR(200) | Nullable |
| country_code | CHAR(2) | Nullable |
| website_url | TEXT | Nullable |
| linkedin_url | TEXT | Nullable |
| github_url | TEXT | Nullable |
| profile_visibility | VARCHAR(30) | Controlled visibility setting |
| referral_discovery_enabled | BOOLEAN | Required; default false |
| created_at | TIMESTAMPTZ | Required |
| updated_at | TIMESTAMPTZ | Required |

Rules:

- `account_context_id` must reference a Candidate context.
- Candidate profile information must not automatically become visible to referrers or employers.
- Referral discovery is opt-in.
- Profile visibility and referral discovery are separate settings.
- A candidate's application snapshot must not change when their profile is edited later.

### 4.3 `referrer_profiles`

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| account_context_id | UUID | FK to account_contexts; unique |
| display_name | VARCHAR(200) | Required |
| professional_title | VARCHAR(200) | Nullable |
| created_at | TIMESTAMPTZ | Required |
| updated_at | TIMESTAMPTZ | Required |

Rules:

- `account_context_id` must reference a Referrer context.
- A referrer is not automatically a recruiter.
- Referrer permissions must not grant employer workspace access.
- Referrers may access candidate information only as authorized by explicit candidate consent.

### 4.4 `candidate_experiences`

- `id UUID PRIMARY KEY`
- `candidate_id UUID NOT NULL FK to candidate_profiles`
- `company_name VARCHAR(200) NOT NULL`
- `job_title VARCHAR(200) NOT NULL`
- `employment_type VARCHAR(50) NULL`
- `location VARCHAR(200) NULL`
- `description TEXT NULL`
- `start_date DATE NULL`
- `end_date DATE NULL`
- `is_current BOOLEAN NOT NULL DEFAULT false`
- `created_at TIMESTAMPTZ NOT NULL`
- `updated_at TIMESTAMPTZ NOT NULL`

Validate date consistency. A current experience should not have a future end date.

### 4.5 `candidate_educations`

- `id UUID PRIMARY KEY`
- `candidate_id UUID NOT NULL FK to candidate_profiles`
- `institution_name VARCHAR(250) NOT NULL`
- `degree VARCHAR(200) NULL`
- `field_of_study VARCHAR(200) NULL`
- `start_date DATE NULL`
- `end_date DATE NULL`
- `description TEXT NULL`
- `created_at TIMESTAMPTZ NOT NULL`
- `updated_at TIMESTAMPTZ NOT NULL`

### 4.6 `candidate_skills`

- `id UUID PRIMARY KEY`
- `candidate_id UUID NOT NULL FK to candidate_profiles`
- `skill_name VARCHAR(120) NOT NULL`
- `normalized_skill_name VARCHAR(120) NOT NULL`
- `created_at TIMESTAMPTZ NOT NULL`

Unique `(candidate_id, normalized_skill_name)`.

### 4.7 `candidate_languages`

- `id UUID PRIMARY KEY`
- `candidate_id UUID NOT NULL FK to candidate_profiles`
- `language_name VARCHAR(100) NOT NULL`
- `proficiency_level VARCHAR(50) NULL`
- `created_at TIMESTAMPTZ NOT NULL`

### 4.8 `candidate_resumes`

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| candidate_id | UUID | FK to candidate_profiles |
| original_file_name | VARCHAR(255) | Required |
| storage_key | TEXT | Required; private storage reference |
| content_type | VARCHAR(100) | Required |
| file_size_bytes | BIGINT | Required; positive |
| is_default | BOOLEAN | Required; default false |
| uploaded_at | TIMESTAMPTZ | Required |
| deleted_at | TIMESTAMPTZ | Nullable |

Rules:

- Store files in private object storage, not public URLs.
- Validate file type, content, and size.
- Scan uploads where suitable security tooling is available.
- Only the owner and explicitly authorized recipients may access a resume.
- Enforce at most one active default resume per candidate using a partial unique index.
- Deleting or replacing a resume must not silently alter a historical application snapshot.
- Historical applications must retain the submitted resume reference and relevant submission-time metadata according to the retention policy.

### 4.9 `candidate_preferences`

Stores job-search preferences separately from the public profile.

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| candidate_id | UUID | FK to candidate_profiles; unique |
| preferred_work_modes | JSONB | Nullable |
| preferred_employment_types | JSONB | Nullable |
| preferred_locations | JSONB | Nullable |
| minimum_salary | NUMERIC(14,2) | Nullable |
| salary_currency | CHAR(3) | Nullable |
| willing_to_relocate | BOOLEAN | Required; default false |
| updated_at | TIMESTAMPTZ | Required |

Validate JSON structure and supported values in the backend.

---

## 5. Companies and employer workspaces

Company identity and permission to recruit for a company are different concepts.

A company may exist as a canonical record before an employer is authorized to represent it on Worknect.

### 5.1 `companies`

Canonical company records.

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| legal_name | VARCHAR(250) | Required |
| display_name | VARCHAR(250) | Required |
| normalized_name | VARCHAR(250) | Required |
| canonical_domain | VARCHAR(255) | Nullable |
| website_url | TEXT | Nullable |
| description | TEXT | Nullable |
| logo_storage_key | TEXT | Nullable |
| logo_provider | VARCHAR(50) | Nullable |
| logo_updated_at | TIMESTAMPTZ | Nullable |
| verification_status | VARCHAR(30) | Controlled status |
| created_at | TIMESTAMPTZ | Required |
| updated_at | TIMESTAMPTZ | Required |

Rules:

- Avoid duplicate canonical company records.
- Use verified domains and other reliable evidence to resolve company identity.
- Logo availability does not establish employer authorization.
- Use a neutral fallback when no trustworthy logo is available.
- External logo providers must remain replaceable.
- Do not make a third-party logo service a required dependency for company creation.

### 5.2 `employer_workspaces`

Represents an employer workspace.

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| company_id | UUID | Nullable FK to companies |
| workspace_name | VARCHAR(250) | Required |
| workspace_status | VARCHAR(30) | Controlled status |
| created_at | TIMESTAMPTZ | Required |
| updated_at | TIMESTAMPTZ | Required |

An independent employer workspace may exist without a canonical company record where the platform permits it.

### 5.3 `employer_memberships`

Connects users to employer workspaces.

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| workspace_id | UUID | FK to employer_workspaces |
| user_id | UUID | FK to users |
| role | VARCHAR(30) | Owner, Admin, Recruiter |
| membership_status | VARCHAR(30) | Invited, Active, Suspended, Revoked |
| invited_by_user_id | UUID | Nullable FK to users |
| joined_at | TIMESTAMPTZ | Nullable |
| created_at | TIMESTAMPTZ | Required |
| updated_at | TIMESTAMPTZ | Required |

Constraints and rules:

- Unique `(workspace_id, user_id)`.
- Only authorized workspace owners/admins may manage memberships.
- Recruiters must not gain workspace-owner permissions.
- Every workspace operation must validate active membership and role server-side.
- Switching to an Employer context does not bypass membership validation.
- A revoked or suspended membership must not authorize access.

### 5.4 `company_verifications`

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| company_id | UUID | FK to companies |
| workspace_id | UUID | FK to employer_workspaces |
| submitted_by_user_id | UUID | FK to users |
| verification_method | VARCHAR(50) | Required |
| evidence_storage_key | TEXT | Nullable; private |
| status | VARCHAR(30) | Pending, Approved, Rejected, NeedsReview |
| reviewed_by_user_id | UUID | Nullable FK to users |
| reviewed_at | TIMESTAMPTZ | Nullable |
| review_notes | TEXT | Restricted access |
| created_at | TIMESTAMPTZ | Required |

Rules:

- Verification must establish authority to represent the company, not merely the existence of the company.
- Evidence must be private and accessible only to authorized reviewers.
- Verification decisions must be auditable.
- Company verification and employer membership authorization are separate checks.

---

## 6. Jobs module

### 6.1 `jobs`

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| workspace_id | UUID | FK to employer_workspaces |
| company_id | UUID | Nullable FK to companies |
| created_by_user_id | UUID | FK to users |
| title | VARCHAR(250) | Required |
| slug | VARCHAR(300) | Required |
| description | TEXT | Required |
| responsibilities | TEXT | Nullable |
| requirements | TEXT | Nullable |
| employment_type | VARCHAR(50) | Controlled value |
| work_mode | VARCHAR(30) | Remote, Hybrid, Onsite |
| experience_min_years | NUMERIC(4,1) | Nullable |
| experience_max_years | NUMERIC(4,1) | Nullable |
| salary_min | NUMERIC(14,2) | Nullable |
| salary_max | NUMERIC(14,2) | Nullable |
| salary_currency | CHAR(3) | Nullable |
| salary_period | VARCHAR(20) | Nullable |
| location_text | VARCHAR(250) | Nullable |
| country_code | CHAR(2) | Nullable |
| status | VARCHAR(30) | Draft, Published, Paused, Closed, Archived |
| published_at | TIMESTAMPTZ | Nullable |
| expires_at | TIMESTAMPTZ | Nullable |
| created_at | TIMESTAMPTZ | Required |
| updated_at | TIMESTAMPTZ | Required |

Constraints and rules:

- Validate salary minimum does not exceed salary maximum.
- Validate minimum experience does not exceed maximum experience.
- A published job must have the required publication fields.
- Only authorized workspace members may create, edit, pause, publish, or close jobs.
- Candidates may apply only while a job is accepting applications.
- A job's status and application eligibility must be checked on the server at submission time.
- Use pagination for job search and listing endpoints.
- Use PostgreSQL full-text search initially unless measured requirements justify another service.

### 6.2 `job_skills`

- `id UUID PRIMARY KEY`
- `job_id UUID NOT NULL FK to jobs`
- `skill_name VARCHAR(120) NOT NULL`
- `normalized_skill_name VARCHAR(120) NOT NULL`
- `is_required BOOLEAN NOT NULL DEFAULT false`
- `created_at TIMESTAMPTZ NOT NULL`

Unique `(job_id, normalized_skill_name)`.

### 6.3 `job_locations`

Supports jobs with multiple eligible locations.

- `id UUID PRIMARY KEY`
- `job_id UUID NOT NULL FK to jobs`
- `country_code CHAR(2) NULL`
- `region VARCHAR(150) NULL`
- `city VARCHAR(150) NULL`
- `location_text VARCHAR(250) NULL`

### 6.4 `job_status_history`

- `id UUID PRIMARY KEY`
- `job_id UUID NOT NULL FK to jobs`
- `previous_status VARCHAR(30) NULL`
- `new_status VARCHAR(30) NOT NULL`
- `changed_by_user_id UUID NULL FK to users`
- `reason TEXT NULL`
- `created_at TIMESTAMPTZ NOT NULL`

Append-oriented history. Do not silently overwrite previous status transitions.

### 6.5 `job_bookmarks`

- `id UUID PRIMARY KEY`
- `candidate_id UUID NOT NULL FK to candidate_profiles`
- `job_id UUID NOT NULL FK to jobs`
- `created_at TIMESTAMPTZ NOT NULL`

Unique `(candidate_id, job_id)`.

---

## 7. Applications module

Applications are historical business records. A candidate may apply to the same job again only after withdrawing the previous application.

A reapplication must create a new record. It must never reactivate or overwrite the old application.

### 7.1 `applications`

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| job_id | UUID | FK to jobs |
| candidate_id | UUID | FK to candidate_profiles |
| resume_id | UUID | Nullable FK to candidate_resumes |
| reapplication_of_application_id | UUID | Nullable self-reference to applications.id |
| status | VARCHAR(40) | Controlled application status |
| cover_letter | TEXT | Nullable |
| application_snapshot | JSONB | Required; submission-time candidate snapshot |
| resume_snapshot | JSONB | Nullable; submission-time resume metadata/reference |
| applied_at | TIMESTAMPTZ | Required |
| last_meaningful_response_at | TIMESTAMPTZ | Nullable |
| closed_at | TIMESTAMPTZ | Nullable |
| created_at | TIMESTAMPTZ | Required |
| updated_at | TIMESTAMPTZ | Required |

Application statuses:

- `Applied`
- `UnderReview`
- `Shortlisted`
- `InterviewInvited`
- `InterviewScheduled`
- `InterviewCompleted`
- `OfferSent`
- `Hired`
- `Rejected`
- `Withdrawn`
- `NoResponseFromEmployer`
- `JobClosed`

#### Application uniqueness and reapplication rules

1. A candidate may have multiple historical application records for the same job.
2. Only one non-withdrawn application may exist for a given `(job_id, candidate_id)` pair at a time.
3. Enforce this with a PostgreSQL partial unique index:

   `CREATE UNIQUE INDEX ... ON applications (job_id, candidate_id) WHERE status <> 'Withdrawn';`

4. A candidate may reapply only after the previous application for that job has been withdrawn.
5. Reapplication creates a new application record with a new UUID and a fresh `Applied` status.
6. Never reactivate, overwrite, or reuse the previous application record.
7. Preserve the withdrawn application's status history, snapshots, reminder events, delivery outcomes, and timestamps.
8. `reapplication_of_application_id` may reference the previous withdrawn application.
9. Validate that the referenced application belongs to the same candidate and job and has status `Withdrawn`.
10. The self-reference must not point to the application itself or create a cycle.
11. A new application must use a fresh submission snapshot and its own resume selection/reference.
12. A candidate cannot apply when the job is not accepting applications.
13. Application creation must be transactional and idempotent.
14. The partial unique index is the final database-level protection against concurrent duplicate submissions.
15. A uniqueness conflict must be handled gracefully by the backend and returned as an appropriate application conflict response.

**Important status rule:** Because the partial index excludes only `Withdrawn`, all other statuses block another application for that job, including `Rejected`, `Hired`, `NoResponseFromEmployer`, and `JobClosed`. Reapplication after rejection is not part of the currently approved policy.

#### Snapshot rules

- `application_snapshot` stores the relevant candidate details as they existed at submission time.
- `resume_snapshot` stores the submission-time resume reference and relevant metadata.
- Do not silently rewrite historical snapshots after profile edits.
- Do not make a historical application depend on a mutable current profile representation.
- Apply privacy and retention rules to snapshots, especially when a candidate requests account deletion.

### 7.2 `application_status_history`

- `id UUID PRIMARY KEY`
- `application_id UUID NOT NULL FK to applications`
- `previous_status VARCHAR(40) NULL`
- `new_status VARCHAR(40) NOT NULL`
- `changed_by_user_id UUID NULL FK to users`
- `change_source VARCHAR(30) NOT NULL` — User, Employer, System, Admin
- `notes TEXT NULL`
- `created_at TIMESTAMPTZ NOT NULL`

Rules:

- Append-oriented history.
- Every valid status transition must create a history record.
- Do not silently overwrite earlier history.
- Withdrawal must create a `Withdrawn` status-history event.
- Reapplication creates a separate status-history sequence under the new application ID.
- Late employer responses must be recorded without deleting the previous non-response history.

### 7.3 `application_response_tracking`

Stores response-accountability state independently for each application.

| Column | Type | Rules |
|---|---|---|
| id | UUID | Primary key |
| application_id | UUID | FK to applications; unique |
| first_reminder_due_at | TIMESTAMPTZ | Required |
| second_reminder_due_at | TIMESTAMPTZ | Required |
| final_reminder_due_at | TIMESTAMPTZ | Required |
| no_response_recorded_at | TIMESTAMPTZ | Nullable |
| last_meaningful_response_at | TIMESTAMPTZ | Nullable |
| tracking_paused_at | TIMESTAMPTZ | Nullable |
| created_at | TIMESTAMPTZ | Required |
| updated_at | TIMESTAMPTZ | Required |

#### Reminder-cycle rules

1. Every application has its own independent response-tracking record.
2. Calculate reminder deadlines from that application's `applied_at`.
3. First reminder: 24 hours after application submission.
4. Second reminder: 48 hours after application submission.
5. Final reminder: 72 hours after application submission.
6. A reapplication creates a new application ID and a new response-tracking record.
7. A reapplication starts a completely fresh 24/48/72-hour cycle based on the new application's `applied_at`.
8. Never reuse, reset, or transfer an old application's tracking record to a reapplication.
9. Withdrawal pauses the withdrawn application's reminder tracking.
10. Preserve the withdrawn application's tracking record and its historical events.
11. A withdrawn application must not receive further reminders.
12. If no meaningful employer response is recorded after the final threshold, update that application to `NoResponseFromEmployer`.
13. Automated acknowledgements do not count as meaningful responses.
14. Meaningful responses include review, information requests, shortlisting, interview invitations, and explicit rejection.
15. A meaningful response must update the relevant tracking record and the application's response timestamp.
16. Stop pending reminders after withdrawal, rejection, hiring, or other conditions where reminders no longer apply.
17. `NoResponseFromEmployer` stops further reminders but does not prevent the employer from responding later.
18. Record late meaningful responses in status history and preserve the original non-response record.
19. Do not change `NoResponseFromEmployer` into `Rejected` unless the employer explicitly rejects the candidate.
20. Reminder processing must be idempotent per application and reminder stage.
21. Use a background job to process due reminders; do not rely on in-memory timers inside an API instance.

### 7.4 `application_reminder_events`

- `id UUID PRIMARY KEY`
- `application_id UUID NOT NULL FK to applications`
- `reminder_stage VARCHAR(20) NOT NULL` — 24h, 48h, 72h
- `scheduled_at TIMESTAMPTZ NOT NULL`
- `processed_at TIMESTAMPTZ NULL`
- `delivery_status VARCHAR(30) NOT NULL`
- `created_at TIMESTAMPTZ NOT NULL`

Constraints and rules:

- Unique `(application_id, reminder_stage)`.
- Prevent duplicate reminder events for the same application and stage.
- Events belonging to withdrawn applications remain historical records.
- Never reuse reminder events for a later application.
- A new application has its own reminder event sequence because it has a new application ID.
- Record delivery failures and retry outcomes without creating duplicate logical reminders.

---

## 8. Interviews and offers

Doom Hire creates an interview invitation, not an instant employment offer.

### 8.1 `interviews`

- `id UUID PRIMARY KEY`
- `application_id UUID NOT NULL FK to applications`
- `created_by_user_id UUID NOT NULL FK to users`
- `interview_type VARCHAR(30) NOT NULL` — Online, Phone, InPerson
- `scheduled_start_at TIMESTAMPTZ NULL`
- `scheduled_end_at TIMESTAMPTZ NULL`
- `timezone_id VARCHAR(100) NULL` — IANA timezone
- `meeting_location_or_url TEXT NULL`
- `invitation_message TEXT NULL`
- `status VARCHAR(30) NOT NULL` — Invited, Accepted, Declined, RescheduleRequested, Scheduled, Completed, Cancelled
- `created_at TIMESTAMPTZ NOT NULL`
- `updated_at TIMESTAMPTZ NOT NULL`

Rules:

- Validate end time is later than start time when scheduled.
- Store timestamps in UTC and retain the IANA timezone identifier.
- Do not expose private meeting links to unauthorized users.
- Candidate may accept, decline, or request another time.
- Interview invitations must be associated with the correct application.
- Creating an interview invitation is not equivalent to hiring a candidate.

### 8.2 `interview_events`

- `id UUID PRIMARY KEY`
- `interview_id UUID NOT NULL FK to interviews`
- `actor_user_id UUID NULL FK to users`
- `event_type VARCHAR(40) NOT NULL`
- `details JSONB NULL`
- `created_at TIMESTAMPTZ NOT NULL`

Append-oriented event history.

### 8.3 `offers`

- `id UUID PRIMARY KEY`
- `application_id UUID NOT NULL FK to applications`
- `created_by_user_id UUID NOT NULL FK to users`
- `status VARCHAR(30) NOT NULL` — Draft, Sent, Accepted, Declined, Withdrawn, Expired
- `currency CHAR(3) NULL`
- `salary_amount NUMERIC(14,2) NULL`
- `offer_details JSONB NULL`
- `sent_at TIMESTAMPTZ NULL`
- `expires_at TIMESTAMPTZ NULL`
- `responded_at TIMESTAMPTZ NULL`
- `created_at TIMESTAMPTZ NOT NULL`
- `updated_at TIMESTAMPTZ NOT NULL`

Rules:

- Validate currency and salary values.
- Offer details and documents require strict access control.
- Record offer status changes.
- An application must not be marked `Hired` merely because an offer was sent.
- Hiring must follow the approved offer acceptance and application transition workflow.

---

## 9. Referrals module

Referrals are a core Worknect feature and must remain separate from ordinary job applications.

No paid referrals, referral fees, or guaranteed hiring outcomes.

A referrer must verify their company affiliation where required. Candidate discovery and data sharing require explicit candidate control and consent.

### 9.1 `referral_requests`

- `id UUID PRIMARY KEY`
- `candidate_id UUID NOT NULL FK to candidate_profiles`
- `referrer_profile_id UUID NOT NULL FK to referrer_profiles`
- `company_id UUID NULL FK to companies`
- `message TEXT NULL`
- `status VARCHAR(30) NOT NULL` — Pending, Accepted, Declined, Withdrawn, Expired
- `requested_at TIMESTAMPTZ NOT NULL`
- `responded_at TIMESTAMPTZ NULL`
- `created_at TIMESTAMPTZ NOT NULL`

Rules:

- Candidate must have enabled referral discovery for discovery-based requests.
- Candidate approval is required before sharing protected profile information.
- Apply rate limits to prevent unsolicited referral spam.
- A referrer must not gain recruiter access through a referral relationship.
- Candidate visibility and referral consent must be enforced server-side.

### 9.2 `referral_consents`

- `id UUID PRIMARY KEY`
- `referral_request_id UUID NOT NULL FK to referral_requests`
- `candidate_id UUID NOT NULL FK to candidate_profiles`
- `referrer_profile_id UUID NOT NULL FK to referrer_profiles`
- `consent_status VARCHAR(30) NOT NULL` — Granted, Denied, Revoked
- `permitted_data JSONB NOT NULL`
- `granted_at TIMESTAMPTZ NULL`
- `revoked_at TIMESTAMPTZ NULL`
- `created_at TIMESTAMPTZ NOT NULL`

Rules:

- Consent must be specific, limited, and auditable.
- Record which categories of candidate information may be shared.
- Revocation must prevent future access where legally and technically applicable.
- Do not interpret consent for one referral as blanket consent for unrelated referrals.
- Keep the consent history.

### 9.3 `referrals`

Tracks a referral separately from a normal job application.

- `id UUID PRIMARY KEY`
- `referral_request_id UUID NOT NULL FK to referral_requests`
- `candidate_id UUID NOT NULL FK to candidate_profiles`
- `referrer_profile_id UUID NOT NULL FK to referrer_profiles`
- `company_id UUID NOT NULL FK to companies`
- `job_id UUID NULL FK to jobs`
- `status VARCHAR(30) NOT NULL` — Submitted, InProgress, Acknowledged, Completed, Declined, Withdrawn
- `submitted_at TIMESTAMPTZ NULL`
- `created_at TIMESTAMPTZ NOT NULL`
- `updated_at TIMESTAMPTZ NOT NULL`

Rules:

- A referral is not an application.
- Referral status must not silently change an application status.
- Candidate consent must exist for the information shared.
- Verify referrer affiliation and applicable company authorization.
- No paid referrals, referral fees, or guarantees.

### 9.4 `referral_events`

- `id UUID PRIMARY KEY`
- `referral_id UUID NOT NULL FK to referrals`
- `event_type VARCHAR(40) NOT NULL`
- `actor_user_id UUID NULL FK to users`
- `details JSONB NULL`
- `created_at TIMESTAMPTZ NOT NULL`

Append-oriented referral history.

---

## 10. Messaging module

### 10.1 `conversations`

- `id UUID PRIMARY KEY`
- `conversation_type VARCHAR(30) NOT NULL` — CandidateRecruiter, Referral, Support
- `created_at TIMESTAMPTZ NOT NULL`
- `updated_at TIMESTAMPTZ NOT NULL`

### 10.2 `conversation_participants`

- `id UUID PRIMARY KEY`
- `conversation_id UUID NOT NULL FK to conversations`
- `user_id UUID NOT NULL FK to users`
- `participant_role VARCHAR(30) NOT NULL`
- `joined_at TIMESTAMPTZ NOT NULL`
- `left_at TIMESTAMPTZ NULL`
- `last_read_at TIMESTAMPTZ NULL`

Rules:

- Prevent duplicate active participation for the same user and conversation.
- Only authorized participants may access the conversation.
- Workspace membership alone must not automatically expose private conversations.
- Participant access must be checked on every read and send operation.

### 10.3 `messages`

- `id UUID PRIMARY KEY`
- `conversation_id UUID NOT NULL FK to conversations`
- `sender_user_id UUID NOT NULL FK to users`
- `message_type VARCHAR(30) NOT NULL` — Text, Attachment, System
- `message_text TEXT NULL`
- `created_at TIMESTAMPTZ NOT NULL`
- `edited_at TIMESTAMPTZ NULL`
- `deleted_at TIMESTAMPTZ NULL`

Rules:

- Only conversation participants may read or send messages.
- Validate sender participation on every send.
- Apply message size and rate limits.
- Preserve appropriate moderation and audit records.
- Do not expose private conversations to unrelated employer workspace members.
- Message edit and deletion policies must be defined separately from audit history.

### 10.4 `message_attachments`

Supports multiple attachments per message through a separate relationship.

- `id UUID PRIMARY KEY`
- `message_id UUID NOT NULL FK to messages`
- `attachment_id UUID NOT NULL FK to file_attachments`
- `created_at TIMESTAMPTZ NOT NULL`

Unique `(message_id, attachment_id)`.

### 10.5 `file_attachments`

Common private attachment metadata.

- `id UUID PRIMARY KEY`
- `uploaded_by_user_id UUID NOT NULL FK to users`
- `storage_key TEXT NOT NULL`
- `original_file_name VARCHAR(255) NOT NULL`
- `content_type VARCHAR(100) NOT NULL`
- `file_size_bytes BIGINT NOT NULL`
- `created_at TIMESTAMPTZ NOT NULL`
- `deleted_at TIMESTAMPTZ NULL`

Rules:

- Store files in private storage.
- Validate file type, content, and size.
- Authorize every download.
- Do not expose raw storage keys or public object URLs.
- Apply retention rules appropriate to the attachment's purpose.

---

## 11. Notifications module

### 11.1 `notifications`

- `id UUID PRIMARY KEY`
- `user_id UUID NOT NULL FK to users`
- `notification_type VARCHAR(60) NOT NULL`
- `title VARCHAR(250) NOT NULL`
- `body TEXT NOT NULL`
- `related_entity_type VARCHAR(50) NULL`
- `related_entity_id UUID NULL`
- `read_at TIMESTAMPTZ NULL`
- `created_at TIMESTAMPTZ NOT NULL`

Rules:

- Notifications belong to a specific user.
- Related entity access must still be authorized when a notification is opened.
- Notifications must not expose private information to unauthorized users.
- Keep in-app notification records independently from email delivery.

### 11.2 `notification_deliveries`

Tracks delivery attempts through supported channels.

- `id UUID PRIMARY KEY`
- `notification_id UUID NOT NULL FK to notifications`
- `channel VARCHAR(30) NOT NULL` — InApp, Email
- `status VARCHAR(30) NOT NULL` — Pending, Sent, Failed, Retrying
- `attempt_count INTEGER NOT NULL DEFAULT 0`
- `last_attempt_at TIMESTAMPTZ NULL`
- `delivered_at TIMESTAMPTZ NULL`
- `provider_reference VARCHAR(255) NULL`
- `created_at TIMESTAMPTZ NOT NULL`

Rules:

- Email delivery failure must not erase an in-app notification.
- Delivery retries must be idempotent.
- Avoid duplicate user-visible notifications for the same logical event.
- Do not store provider secrets in this table.

---

## 12. Moderation and platform safety

### 12.1 `reports`

- `id UUID PRIMARY KEY`
- `reported_by_user_id UUID NOT NULL FK to users`
- `reported_user_id UUID NULL FK to users`
- `reported_entity_type VARCHAR(50) NOT NULL`
- `reported_entity_id UUID NOT NULL`
- `reason VARCHAR(60) NOT NULL`
- `description TEXT NULL`
- `status VARCHAR(30) NOT NULL` — Pending, Reviewing, Resolved, Dismissed
- `created_at TIMESTAMPTZ NOT NULL`
- `updated_at TIMESTAMPTZ NOT NULL`

### 12.2 `moderation_actions`

- `id UUID PRIMARY KEY`
- `report_id UUID NULL FK to reports`
- `target_user_id UUID NULL FK to users`
- `action_type VARCHAR(50) NOT NULL`
- `reason TEXT NOT NULL`
- `performed_by_user_id UUID NOT NULL FK to users`
- `created_at TIMESTAMPTZ NOT NULL`

### 12.3 `user_blocks`

- `id UUID PRIMARY KEY`
- `blocker_user_id UUID NOT NULL FK to users`
- `blocked_user_id UUID NOT NULL FK to users`
- `created_at TIMESTAMPTZ NOT NULL`

Constraints:

- Unique `(blocker_user_id, blocked_user_id)`.
- A user cannot block themselves.

Moderation rules:

- Scam detection signals are review flags, not automatic proof of fraud.
- Provide appropriate human review and appeal processes.
- Restrict access to reports and moderation records.
- Record important moderation actions in the audit log.

---

## 13. Audit logs and idempotency

### 13.1 `audit_logs`

- `id UUID PRIMARY KEY`
- `actor_user_id UUID NULL FK to users`
- `action VARCHAR(120) NOT NULL`
- `entity_type VARCHAR(80) NOT NULL`
- `entity_id UUID NULL`
- `workspace_id UUID NULL FK to employer_workspaces`
- `correlation_id VARCHAR(100) NULL`
- `ip_address INET NULL`
- `metadata JSONB NULL`
- `created_at TIMESTAMPTZ NOT NULL`

Rules:

- Restrict audit-log access.
- Do not record passwords, tokens, private resume contents, or unnecessary personal data.
- Record important permission changes, verification decisions, application transitions, referral consent changes, and moderation actions.
- Define retention and deletion rules.
- Treat audit records as append-oriented.

### 13.2 `idempotency_records`

- `id UUID PRIMARY KEY`
- `user_id UUID NOT NULL FK to users`
- `idempotency_key VARCHAR(255) NOT NULL`
- `request_hash TEXT NOT NULL`
- `response_status INTEGER NULL`
- `response_body JSONB NULL`
- `created_at TIMESTAMPTZ NOT NULL`
- `expires_at TIMESTAMPTZ NOT NULL`

Unique `(user_id, idempotency_key)`.

Rules:

- Repeated requests with the same key and same request content must not create duplicate business actions.
- Reuse of a key with different request content must be rejected.
- Apply to application submissions, referral actions, and other retry-sensitive operations.
- Retain records for a documented period appropriate to the operation.
- Do not use idempotency records as a substitute for database uniqueness constraints.

---

## 14. Background processing and scheduled work

Background processing is required for application reminders, notification delivery, cleanup, and other asynchronous operations.

### 14.1 General rules

- PostgreSQL remains the authoritative source for business state.
- Background jobs must be safe to retry.
- Jobs must use idempotency and appropriate concurrency controls.
- Record processing attempts and failures.
- Do not rely on an in-memory timer inside an individual API instance for critical scheduled work.
- Multiple workers must not process the same logical event concurrently without coordination.
- Use transactions when recording job completion and business-state changes.

### 14.2 Future `background_jobs` table

A dedicated database-backed job table may be introduced when background processing is implemented.

Potential fields:

- `id UUID PRIMARY KEY`
- `job_type VARCHAR(100) NOT NULL`
- `payload JSONB NOT NULL`
- `status VARCHAR(30) NOT NULL`
- `available_at TIMESTAMPTZ NOT NULL`
- `attempt_count INTEGER NOT NULL DEFAULT 0`
- `locked_at TIMESTAMPTZ NULL`
- `locked_by VARCHAR(150) NULL`
- `last_error TEXT NULL`
- `created_at TIMESTAMPTZ NOT NULL`
- `completed_at TIMESTAMPTZ NULL`

This is a proposed future table, not a required initial migration.

The final background-processing approach must be reviewed against the zero-cost-first deployment requirement.

---

## 15. Key relationships

Conceptual relationship overview:

```text
users
 ├── user_credentials
 ├── user_sessions
 ├── email_verification_tokens
 ├── password_reset_tokens
 └── account_contexts
      ├── candidate_profiles
      │    ├── candidate_experiences
      │    ├── candidate_educations
      │    ├── candidate_skills
      │    ├── candidate_languages
      │    ├── candidate_resumes
      │    ├── candidate_preferences
      │    ├── job_bookmarks
      │    ├── applications
      │    │    ├── application_status_history
      │    │    ├── application_response_tracking
      │    │    ├── application_reminder_events
      │    │    ├── interviews
      │    │    │    └── interview_events
      │    │    └── offers
      │    └── referral_requests
      └── referrer_profiles
           ├── referral_requests
           └── referrals

companies
 ├── employer_workspaces
 │    ├── employer_memberships
 │    ├── company_verifications
 │    └── jobs
 │         ├── job_skills
 │         ├── job_locations
 │         ├── job_status_history
 │         └── applications
 └── referrals

referral_requests
 ├── referral_consents
 └── referrals
      └── referral_events

conversations
 ├── conversation_participants
 └── messages
      └── message_attachments
           └── file_attachments

users
 ├── notifications
 │    └── notification_deliveries
 ├── reports
 ├── moderation_actions
 ├── user_blocks
 └── audit_logs

users
 └── idempotency_records
```

The diagram is conceptual. The table definitions and foreign-key rules in this document take precedence over the diagram.

---

## 16. Indexing strategy

Initial index candidates:

| Table | Index or constraint |
|---|---|
| users | Unique `normalized_email` |
| user_credentials | Unique `user_id` |
| user_sessions | Unique `session_token_hash` |
| user_sessions | `(user_id, expires_at)` |
| email_verification_tokens | Unique `token_hash` |
| password_reset_tokens | Unique `token_hash` |
| account_contexts | Unique `(user_id, account_type)` |
| candidate_profiles | Unique `account_context_id` |
| candidate_experiences | `(candidate_id, start_date)` |
| candidate_educations | `(candidate_id, end_date)` |
| candidate_skills | Unique `(candidate_id, normalized_skill_name)` |
| candidate_resumes | Partial unique active default resume per candidate |
| employer_memberships | Unique `(workspace_id, user_id)` |
| employer_memberships | `(user_id, membership_status)` |
| company_verifications | `(workspace_id, status, created_at)` |
| jobs | `(status, published_at)` |
| jobs | `(workspace_id, status)` |
| jobs | `(company_id, status)` |
| job_skills | `(normalized_skill_name, job_id)` |
| job_locations | `(country_code, region, city)` |
| job_bookmarks | Unique `(candidate_id, job_id)` |
| applications | Partial unique `(job_id, candidate_id)` where `status <> 'Withdrawn'` |
| applications | `(candidate_id, created_at)` |
| applications | `(job_id, status, created_at)` |
| applications | `(reapplication_of_application_id)` where applicable |
| application_status_history | `(application_id, created_at)` |
| application_response_tracking | Unique `application_id` |
| application_response_tracking | `(final_reminder_due_at)` for active tracking |
| application_reminder_events | Unique `(application_id, reminder_stage)` |
| interviews | `(application_id, scheduled_start_at)` |
| offers | `(application_id, status)` |
| referral_requests | `(candidate_id, status, requested_at)` |
| referrals | `(referrer_profile_id, created_at)` |
| referral_consents | `(referral_request_id, consent_status)` |
| conversation_participants | `(user_id, conversation_id)` |
| messages | `(conversation_id, created_at)` |
| message_attachments | Unique `(message_id, attachment_id)` |
| notifications | `(user_id, read_at, created_at)` |
| notification_deliveries | `(notification_id, status)` |
| reports | `(status, created_at)` |
| user_blocks | Unique `(blocker_user_id, blocked_user_id)` |
| audit_logs | `(entity_type, entity_id, created_at)` |
| idempotency_records | Unique `(user_id, idempotency_key)` |

Final indexes must be based on actual query plans and workload.

Avoid creating unnecessary indexes on every column. Review index usefulness after measuring query performance.

---

## 17. Data integrity and deletion policy

1. Use foreign keys for relational integrity.
2. Prefer restrictive deletion for important historical business records.
3. Use explicit account deletion workflows.
4. Define whether personal data must be anonymized, deleted, or retained for legal obligations.
5. Preserve necessary application, referral, consent, and audit history without retaining unnecessary personal data.
6. Use transactions for multi-table business operations.
7. Avoid cascading deletion through critical business history without an explicit reviewed policy.
8. Use database check constraints for simple invariants where practical.
9. Ensure application reapplication does not delete or overwrite the previous application.
10. Ensure reminder events remain attached to the application that generated them.
11. Define how deleted or unavailable resume files affect historical application access.
12. Define retention periods for messages, attachments, verification evidence, sessions, and logs.
13. Ensure deletion and anonymization operations are auditable.
14. Do not promise permanent retention of personal information where privacy law requires deletion.

---

## 18. Privacy and authorization rules

1. Candidates control profile visibility and referral discovery.
2. Candidate resume access requires ownership or explicit authorization.
3. Referrers can access only information permitted by candidate consent.
4. Recruiters can access candidate application data only through authorized workspace/job relationships.
5. Employer workspace membership must be checked server-side.
6. A user switching account contexts does not bypass authorization.
7. Referrer permissions must not become recruiter permissions.
8. Private messages are visible only to authorized conversation participants and approved moderation processes.
9. Sensitive evidence and attachments use private storage.
10. All access to protected resources must be authorized by the backend.
11. Application snapshots must be protected as private candidate data.
12. Consent revocation must prevent future access where applicable.
13. Apply data minimization and retention policies appropriate to applicable privacy laws.
14. Never expose private storage keys, session tokens, verification tokens, or password hashes through APIs.
15. Ads must not be placed inside sensitive application, messaging, interview scheduling, offer, or referral-consent flows.

---

## 19. Performance, reliability, and scalability

- Use pagination for potentially large collections.
- Avoid N+1 database queries.
- Use projections to retrieve only required fields.
- Use transactions for multi-step business operations.
- Use optimistic concurrency where simultaneous edits could cause conflicts.
- Use asynchronous database operations.
- Configure command and request timeouts.
- Use structured logging and correlation IDs.
- Add Redis caching only for suitable, non-authoritative data.
- Monitor slow queries and query plans.
- Plan automated database backups and restoration tests.
- Use connection pooling appropriately.
- Do not introduce partitioning or distributed infrastructure before measurements justify it.
- Keep database operations and API authorization checks predictable.
- Design background processing to support retries and multiple workers.
- Use read replicas only when actual read workload justifies them.
- Do not compromise data durability or security to remain within a free hosting tier.

---

## 20. Proposed implementation order

Implement and review the schema in stages:

1. Identity, credentials, sessions, verification tokens, and account contexts.
2. Candidate profiles and candidate supporting tables.
3. Companies, employer workspaces, memberships, and company verification.
4. Jobs, skills, locations, status history, and bookmarks.
5. Applications, reapplication rules, status history, and response tracking.
6. Interviews and offers.
7. Referrals, consent, and referral history.
8. Conversations, participants, messages, and attachments.
9. Notifications and delivery tracking.
10. Reports, moderation, user blocks, audit logs, and idempotency.
11. Background processing and operational improvements.

Do not create all tables in one migration without reviewing the relevant module designs.

---

## 21. Decisions already established

The following are approved Worknect product/database decisions and should not be treated as unresolved open questions:

1. One underlying user identity can have separate Candidate, Referrer, and Employer contexts.
2. Context switching must not merge data or permissions.
3. Employer workspace membership and role authorization are validated server-side.
4. Referrers are distinct from recruiters.
5. Referral discovery is opt-in and candidate-controlled.
6. Candidate consent is required before protected data is shared with a referrer.
7. Referrals are tracked separately from job applications.
8. No paid referrals or referral guarantees.
9. Doom Hire creates an interview invitation, not an instant employment offer.
10. Candidates may reapply after withdrawing an earlier application.
11. A reapplication creates a new application record with a new UUID.
12. Historical withdrawn applications and their status history remain preserved.
13. Only one non-withdrawn application may exist for a candidate/job pair.
14. Reapplication starts a new, independent reminder cycle.
15. Application reminders are scheduled at 24, 48, and 72 hours.
16. Automated acknowledgements do not count as meaningful employer responses.
17. Employer non-response must not be recorded as rejection.
18. Late employer responses must preserve the original non-response history.
19. PostgreSQL is the authoritative source of business data.
20. Schema changes must be reviewed before migrations are created.

---

## 22. Remaining decisions before production migrations

These are genuine implementation details that still require technical review:

1. Exact application status-transition matrix, including allowed late-response transitions.
2. Final snapshot field selection and privacy/retention behavior.
3. Resume and attachment storage provider and retention policy.
4. Session expiration, rotation, refresh, and revocation implementation.
5. Email delivery provider and verification workflow.
6. Company verification evidence and reviewer workflow.
7. Background job implementation and worker concurrency strategy.
8. Account deletion, anonymization, and retention requirements for international users.
9. Exact full-text search strategy and whether PostgreSQL search is sufficient for the MVP.
10. Whether additional relational tables are required for billing-free advertising consent and preferences when advertising is introduced.
11. Whether a dedicated file-attachment model should be extended for resume, verification, and message use cases or separated by security boundary.
12. Final foreign-key delete behaviors and check constraints after entity relationship review.

These decisions must be documented before the affected migrations are generated.

---

## 23. EF Core implementation and migration rules

For every schema implementation:

1. Review the relevant section of this document.
2. Define entity classes and relationships.
3. Configure keys, foreign keys, indexes, and constraints using EF Core configuration.
4. Review generated migration code.
5. Verify PostgreSQL-specific behavior, especially partial unique indexes and JSONB fields.
6. Test migrations against a development database.
7. Test rollback or recovery procedures where appropriate.
8. Test authorization and business behavior that depends on the schema.
9. Update this document if the approved design changes.
10. Commit the migration and corresponding documentation together.

Important PostgreSQL considerations:

- Partial unique indexes must be explicitly configured and verified.
- Do not assume a normal EF Core unique index can represent a filtered uniqueness rule without the correct provider configuration.
- Verify JSONB mappings and query behavior.
- Verify composite relationships and foreign-key delete behaviors.
- Use database transactions for application submission and other multi-record operations.
- Inspect generated SQL before applying migrations.

**No production migration should be created solely from this document without reviewing the corresponding EF Core entity configuration and generated SQL.**

---

**End of Worknect Database Schema Design.**