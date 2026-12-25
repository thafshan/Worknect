# Worknect — Backend Architecture

**Product:** Worknect\
**Tagline:** Connecting talent. Creating opportunities.\
**Document status:** Initial architecture baseline\
**Backend framework:** ASP.NET Core 10\
**Primary database:** PostgreSQL 18.6\

---

## 1. Product and engineering goals

Worknect is a global job marketplace connecting candidates, employers, recruiters and employee referrers.

The platform must support:

- Candidate profiles, resumes and job applications.
- Employer workspaces, company verification and job publishing.
- Employee referrals with candidate consent.
- Job discovery, search and filtering.
- One-click applications (Doom Apply).
- Interview invitations (Doom Hire).
- Candidate–recruiter messaging.
- Application response accountability.
- Notifications, moderation and scam reporting.
- Future AI-powered job matching and recommendations.

### Core principles

1. Free access for candidates, employers, recruiters and referrers.
2. Privacy and explicit consent for candidate data sharing.
3. Secure separation of account contexts and company workspaces.
4. Reliable application and referral tracking.
5. Accessibility and responsive experiences.
6. Global readiness, including time zones and internationalization.
7. Security, performance and reliability from the beginning.
8. Zero-cost-first development and initial deployment, without sacrificing essential security or data durability.

---

## 2. Technology stack

| Layer | Technology |
|---|---|
| Frontend | Next.js, React, TypeScript |
| Backend API | ASP.NET Core 10 |
| Backend language | C# |
| ORM | Entity Framework Core 10 |
| Database | PostgreSQL |
| Cache | Redis (when justified) |
| Real-time communication | SignalR |
| AI service | Python, FastAPI |
| AI/ML | PyTorch, Hugging Face, scikit-learn |
| Automated tests | xUnit, integration tests, Playwright, Pytest |
| API documentation | OpenAPI |
| Version control | Git and GitHub |
| CI/CD | GitHub Actions |
| Containerization | Docker (when introduced) |

Use compatible, exact dependency versions. Avoid floating package versions in production projects.

---

## 3. Overall architecture

Worknect will initially use a **modular monolith**.

The main ASP.NET Core application will contain independently organized business modules. Modules will have explicit responsibilities and should not directly manipulate another module's internal implementation.

```text
                         Worknect Frontend
                          Next.js / React
                                |
                                | HTTPS
                                |
                       ASP.NET Core API
                                |
             +------------------+------------------+
             |                  |                  |
          Identity            Jobs             Applications
             |                  |                  |
          Accounts           Companies          Interviews
             |                  |                  |
          Candidates         Employers           Referrals
             |                  |                  |
             +------------------+------------------+
                                |
                       Application Services
                                |
                    Domain and Persistence Layer
                                |
                     Entity Framework Core
                                |
                          PostgreSQL
                                |
                  +-------------+-------------+
                  |             |             |
                Redis       Background       Storage
                Cache         Workers        Provider
                                |
                           Notifications

                       Separate AI Service
                           Python / FastAPI
```

The diagram represents logical responsibilities, not separate deployed microservices.

### Why a modular monolith?

- Easier initial development and debugging.
- Fewer deployment and infrastructure costs.
- Stronger transactional consistency.
- Clear boundaries between business domains.
- Ability to extract independent services later if justified by scale.

Do not introduce microservices, Kafka or Kubernetes merely for architectural fashion.

---

## 4. Backend module boundaries

The following modules define the initial business architecture.

### 4.1 Identity

Responsible for:

- Registration and login.
- Email verification.
- Password hashing and password changes.
- Session management.
- Account recovery.
- Login security and authentication events.

Identity represents the actual person, not an individual marketplace role.

### 4.2 Accounts

Responsible for:

- Candidate account contexts.
- Referrer account contexts.
- Employer account contexts.
- Account switching.
- Account activation and deactivation.
- Context-specific profile settings.

A single verified identity may have multiple account contexts.

### 4.3 Candidates

Responsible for:

- Candidate profile.
- Skills and experience.
- Education and employment history.
- Resume management.
- Job preferences.
- Referral discovery preferences.
- Profile visibility and privacy controls.

Candidates control what information is visible and shared.

### 4.4 Employers

Responsible for:

- Employer workspaces.
- Workspace membership.
- Owner, administrator and recruiter permissions.
- Company affiliation.
- Employer verification.
- Job publishing permissions.

An employer workspace may contain multiple authorized members.

### 4.5 Companies

Responsible for:

- Canonical company records.
- Company names and domains.
- Company logos.
- Company verification status.
- Company identity and metadata.

A company logo or domain match must never be treated as proof that someone is authorized to recruit for that company.

### 4.6 Jobs

Responsible for:

- Job creation and editing.
- Job descriptions.
- Required skills and qualifications.
- Employment types.
- Locations and remote-work options.
- Salary information.
- Job publication and closure.
- Search, filters and pagination.

### 4.7 Applications

Responsible for:

- Job applications.
- Resume snapshots at application time.
- Application status.
- Duplicate prevention.
- Candidate withdrawal.
- Employer response history.
- Application audit records.

### 4.8 Interviews

Responsible for:

- Interview invitations.
- Scheduling.
- Time zones.
- Candidate acceptance and decline.
- Rescheduling requests.
- Interview completion.

Doom Hire initiates an interview invitation; it does not automatically mean the candidate has been hired.

### 4.9 Referrals

Responsible for:

- Employee/referrer verification.
- Referral discovery.
- Connection requests.
- Candidate consent.
- Resume and profile sharing permissions.
- Referral tracking.

Referrers are not recruiters and must never receive recruiter-level access simply because they have a referrer account.

### 4.10 Messaging

Responsible for:

- Conversations.
- Participants.
- Messages.
- Read status.
- Attachments.
- Reporting and blocking.
- Real-time delivery through SignalR.

### 4.11 Notifications

Responsible for:

- In-app notifications.
- Email notifications.
- Application reminders.
- Interview notifications.
- Referral updates.
- Background notification delivery.

### 4.12 Moderation and administration

Responsible for:

- User reports.
- Job reports.
- Employer reports.
- Scam and phishing signals.
- Moderation decisions.
- Administrative audit records.

Automated scam signals are review indicators, not definitive fraud judgments.

---

## 5. Identity and account isolation

This is one of Worknect's most important architectural decisions.

### 5.1 One identity, multiple account contexts

A person may use the same verified email address for:

- Candidate.
- Referrer.
- Employer.

The person should sign in once and switch between eligible account contexts without maintaining separate authentication sessions.

Recommended logical model:

```text
Identity
  |
  +--- Candidate Account
  |
  +--- Referrer Account
  |
  +--- Employer Account
```

Each context has its own profile, permissions, settings and activity.

### 5.2 Security requirements

- Every account context must have an ownership relationship to the authenticated identity.
- Account switching must be validated by the backend.
- Never trust a client-provided account ID without checking ownership and permissions.
- Authorization must be enforced on every protected resource.
- Candidate, referrer and employer data must not be exposed across contexts without authorization.
- Employer workspace membership must be validated independently.
- Removing or disabling one context must not automatically compromise other eligible contexts.

### 5.3 Employer workspace membership

An employer workspace may contain:

- Owner.
- Administrator.
- Recruiter.

Each role has explicitly defined permissions.

Membership in a company workspace does not grant access to unrelated company workspaces.

---

## 6. Authentication and authorization

### Authentication

Use a reviewed, maintained Argon2id implementation for password hashing. Do not implement cryptographic algorithms ourselves.

Authentication must support:

- Verified email addresses.
- Secure password storage.
- Login and logout.
- Session revocation.
- Password reset.
- Email verification.
- Rate limiting.
- Suspicious login detection.

### Browser sessions

Prefer:

- HttpOnly cookies.
- Secure cookies in production.
- Appropriate SameSite settings.
- CSRF protection for cookie-authenticated state-changing requests.
- Strict CORS allowlists.
- Session expiration and revocation.

Do not store long-lived authentication tokens in localStorage.

Any alternative authentication flow must be designed for the actual client and deployment topology before implementation.

### Authorization

Use both role-based authorization and resource-level authorization.

Examples:

- A candidate can edit their own candidate profile.
- A referrer cannot access a candidate's private resume without consent.
- A recruiter can manage only jobs and applications within authorized employer workspaces.
- An employer cannot access another employer's workspace.
- An administrator must use explicitly authorized administrative permissions.

Authorization must be enforced server-side.

---

## 7. Database architecture

PostgreSQL is the authoritative source of truth.

EF Core manages database access and migrations.

### Database principles

- Use primary keys and foreign keys.
- Enforce important invariants with database constraints.
- Add indexes based on actual query patterns.
- Use unique constraints to prevent duplicate identities and applications where appropriate.
- Use transactions for operations involving multiple related records.
- Use UTC timestamps for stored event times.
- Store time-zone identifiers when scheduling user-facing events.
- Use decimal/numeric types for monetary values.
- Avoid storing sensitive information unnecessarily.
- Record important consent and authorization changes.
- Use soft deletion only where business and privacy requirements justify it.

### Data isolation

Use explicit relationships and authorization checks for:

- Identity ownership.
- Account contexts.
- Employer workspaces.
- Workspace membership.
- Candidate-owned resources.
- Referral permissions.
- Conversation participants.

Do not rely on frontend filtering for data isolation.

### Migrations

Database migrations must be reviewed and version-controlled.

Do not create the first production-oriented migration until the initial schema and relationships have been designed and reviewed.

---

## 8. Application lifecycle

The application lifecycle will support:

```text
Applied
   |
Under Review
   |
Shortlisted
   |
Interview Invited
   |
Interview Scheduled
   |
Interview Completed
   |
Offer Sent
   |
Hired
```

Other possible states:

- Rejected.
- Withdrawn.
- No Response from Employer.
- Job Closed.

Transitions must be validated by backend business rules.

### Recruiter response accountability

For each application:

- 24 hours: first reminder.
- 48 hours: second reminder.
- 72 hours: final reminder.

If there is no meaningful employer response after 72 hours:

- Record No Response from Employer.
- Notify the candidate.
- Preserve the application and its history.
- Record the non-response event.

An automated acknowledgement does not count as a meaningful response.

A late employer response remains possible and must not erase the historical non-response record.

Meaningful responses include status changes, information requests, shortlisting, interview invitations and explicit rejection.

All timers must be processed using reliable background jobs, not browser timers.

---

## 9. Referral architecture

Referrals are a distinct business process.

Required flow:

1. Employee/referrer establishes company affiliation.
2. Referrer discovers candidates who opted into referral discovery.
3. Referrer sends a connection or referral request.
4. Candidate receives the request.
5. Candidate approves or declines.
6. Candidate controls which information and resume are shared.
7. Referrer proceeds through the company's permitted internal referral process.
8. Referral activity is tracked separately from ordinary job applications.

Requirements:

- No paid referrals.
- No guaranteed job placement.
- No unauthorized resume sharing.
- No automatic exposure of private candidate information.
- Consent must be recorded and enforceable.
- Referrals must be independently auditable.

---

## 10. Performance and scalability

Design the system for growth without introducing unnecessary infrastructure early.

### API

- Pagination for collection endpoints.
- Server-side filtering and sorting.
- Asynchronous I/O.
- Request validation.
- Appropriate database indexes.
- Avoid N+1 database queries.
- Use projections for read-heavy endpoints.
- Configure request and external-service timeouts.

### Caching

Redis may be introduced for:

- Frequently requested public job data.
- Carefully selected lookup data.
- Rate-limiting counters.
- Short-lived application cache entries.

Never make Redis the authoritative store for applications, referrals, messages or consent records.

Cache invalidation must be considered when data changes.

### Background processing

Use background workers for:

- Recruiter reminders.
- Email notifications.
- Resume processing.
- Search indexing.
- Cleanup tasks.
- AI processing.

Critical tasks must be durable, retryable and idempotent.

### Scaling

Design for:

- Stateless API instances.
- Horizontal scaling.
- Externalized session state when necessary.
- Load balancing.
- Circuit breakers for external dependencies.
- Idempotency for retryable operations.
- Monitoring of p95 API latency.

Do not deploy unnecessary distributed infrastructure before actual demand requires it.

---

## 11. Security requirements

Security is a core system requirement.

- Argon2id password hashing.
- HTTPS in production.
- Secure cookie configuration.
- CSRF protection where applicable.
- Strict CORS policies.
- Server-side RBAC and resource authorization.
- Input validation.
- Parameterized database operations through EF Core.
- Rate limiting.
- Protection against brute-force login attempts.
- Secure file upload validation.
- Safe resume and attachment access.
- Secret management outside source control.
- Dependency vulnerability monitoring.
- Audit logging for sensitive actions.
- Data minimization and retention policies.
- Protection against IDOR and cross-workspace access.

Never commit passwords, connection strings, private keys or API secrets to Git.

---

## 12. Reliability and observability

The system should provide:

- Structured application logs.
- Correlation IDs.
- OpenTelemetry tracing.
- Health checks.
- Database connectivity monitoring.
- API timeouts.
- Controlled retry policies.
- Integration tests.
- Automated backups.
- Restore testing.
- Deployment health checks.
- Rollback procedures.
- p95 API latency monitoring.

Backups must be stored independently of the primary database and periodically tested.

Free hosting limits must never be treated as a substitute for a reliable backup strategy.

---

## 13. AI service architecture

AI functionality will be isolated in a separate Python/FastAPI service.

Potential responsibilities:

- Job and candidate matching.
- Resume parsing.
- Skill extraction.
- Recommendation ranking.
- Semantic search.
- Future career assistance.

The ASP.NET Core backend remains authoritative for:

- Authentication.
- Authorization.
- Candidate consent.
- Job and application data.
- Business rules.
- Final application decisions.

AI recommendations must not independently make employment decisions or expose private candidate information.

The AI service must receive only the minimum authorized information needed for a task.

---

## 14. File and media storage

Resume and attachment storage should use a provider-independent abstraction.

Requirements:

- Private-by-default storage.
- Authorized access.
- File type and size validation.
- Safe download handling.
- Malware scanning where available.
- Short-lived signed download links where supported.
- Encryption at rest where supported.
- Retention and deletion policies.

Do not store uploaded resume binaries directly in ordinary application logs or public web directories.

---

## 15. Zero-cost-first deployment strategy

The initial development and deployment target is ₹0.

Principles:

- Prefer open-source technologies.
- Use free hosting allowances where suitable.
- Avoid paid API dependencies in the MVP.
- Prevent accidental paid-tier upgrades and overages.
- Keep infrastructure providers replaceable.
- Monitor quotas and service limits.
- Do not compromise database backups, security or privacy for free hosting.

Free tiers can change and may not remain sufficient as the platform grows. A global production service may eventually require paid infrastructure.

A custom domain and infrastructure upgrades can be considered after the platform begins attracting users.

---

## 16. Planned backend directory structure

The backend will evolve toward the following organization:

```text
backend/
│
├── Worknect.slnx
│
├── src/
│   │
│   ├── Worknect.Api/
│   │   ├── Controllers/
│   │   ├── Middleware/
│   │   ├── Extensions/
│   │   ├── Configuration/
│   │   └── Program.cs
│   │
│   ├── Worknect.Domain/
│   │   ├── Common/
│   │   ├── Identity/
│   │   ├── Accounts/
│   │   ├── Candidates/
│   │   ├── Employers/
│   │   ├── Companies/
│   │   ├── Jobs/
│   │   ├── Applications/
│   │   ├── Interviews/
│   │   ├── Referrals/
│   │   ├── Messaging/
│   │   └── Notifications/
│   │
│   ├── Worknect.Application/
│   │   ├── Common/
│   │   ├── Abstractions/
│   │   └── Features/
│   │
│   └── Worknect.Infrastructure/
│       ├── Persistence/
│       ├── Identity/
│       ├── Storage/
│       ├── Email/
│       ├── BackgroundJobs/
│       └── ExternalServices/
│
└── tests/
    ├── Worknect.Api.Tests/
    ├── Worknect.Application.Tests/
    └── Worknect.IntegrationTests/

ai-service/
    └── Python / FastAPI service

docs/
    ├── ARCHITECTURE.md
    ├── DATABASE_SCHEMA.md
    ├── API_SPECIFICATION.md
    ├── SECURITY.md
    ├── PERFORMANCE_AND_SCALABILITY.md
    ├── DEPLOYMENT_AND_COSTS.md
    └── TESTING_STRATEGY.md
```

This is the intended target structure. It is not a claim that these projects and modules have already been implemented.

Project boundaries will be introduced incrementally, with tests and builds kept working at each step.

---

## 17. Implementation sequence

1. Architecture documentation.
2. Database schema and entity relationships.
3. API contracts.
4. Security and authorization design.
5. Backend project structure and dependency boundaries.
6. Initial database entities and EF Core migration.
7. Identity and account contexts.
8. Candidate and employer profiles.
9. Company verification.
10. Jobs and job discovery.
11. Applications and Doom Apply.
12. Interviews and Doom Hire.
13. Referrals and candidate consent.
14. Messaging and notifications.
15. Moderation and administration.
16. AI service integration.
17. Performance and reliability improvements.
18. Deployment and production readiness.

---

## 18. Architecture change policy

Major architectural changes must be documented before implementation.

In particular:

- Account identity and isolation rules.
- Candidate privacy and referral consent.
- Employer workspace permissions.
- Application lifecycle and history.
- Data retention and deletion.
- Authentication and session design.
- External provider dependencies.
- Database schema changes.

Avoid unnecessary abstractions. Prefer simple, testable code with clear business boundaries.

---

**Architecture baseline:** Worknect will begin as a secure, modular ASP.NET Core application backed by PostgreSQL, with a separate Python AI service and a provider-independent infrastructure design.
