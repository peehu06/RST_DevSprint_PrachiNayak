# ExamSphere architecture

This document reflects the current repository source. PostgreSQL migration/application and end-to-end behavior are still pending a local database login.

## Layers and request path

```mermaid
flowchart LR
  Browser[React components] -->|JSON, Authorization Bearer| Controllers[ASP.NET Core controllers]
  Controllers --> Interfaces[Service interfaces]
  Interfaces --> Services[Scoped domain services]
  Services --> Data[ApplicationDbContext / EF Core]
  Data -->|Npgsql SQL| PostgreSQL[(PostgreSQL)]
  Finalizer[AttemptFinalizationWorker] --> Services
  Services -->|DTOs or DomainException| Controllers
  Controllers --> Middleware[ProblemDetails / validation]
  Middleware --> Browser
```

1. React calls the configured `/api` base using `frontend/src/lib/api.js`. It adds a bearer token when a user is signed in and parses RFC Problem Details for failed responses.
2. MVC controllers bind DTOs, apply role attributes and pass the authenticated user ID/role into a service. Data annotations and the API behavior handler return structured 400 errors for invalid models.
3. Scoped services enforce ownership, exam rules and state transitions. They use async EF Core queries through `ApplicationDbContext`.
4. Npgsql persists relational state and database constraints provide a final guard for uniqueness and check rules.
5. ASP.NET Core exception middleware maps domain conflicts, missing resources, validation failures, unique violations and unexpected errors to ProblemDetails. Internal error details are not exposed.
6. `AttemptFinalizationWorker` creates a dependency-injection scope, invokes `IExamAttemptService.FinalizeOverdueAttemptsAsync` immediately and repeats every five seconds. The worker idles if no database connection string is configured.

## Main source areas

| Layer | Location | Responsibilities |
|---|---|---|
| React application | `frontend/src/App.jsx`, `frontend/src/components/` | Session login, role navigation, admin users, subjects/questions, exam setup, attempts, monitoring, dashboards and results. |
| API controllers | `backend/Controllers/` | REST route mapping, DTO binding, role guards and HTTP status codes. |
| DTOs | `backend/DTOs/` | Request/response shapes; student answer options deliberately omit correctness metadata. |
| Services | `backend/Services/` | Authentication, ownership, MCQ rules, exam lifecycle, deadline logic, scoring, results, activity and dashboard counts. |
| Persistence | `backend/Data/ApplicationDbContext.cs`, `backend/Models/`, `backend/Migrations/` | EF relationships, indexes, constraints and generated migration. |
| Security/middleware | `backend/Program.cs`, `backend/Middleware/` | JWT validation, active-account/current-role lookup, CORS, rate limits, Swagger Bearer scheme and ProblemDetails. |
| Background work | `backend/BackgroundServices/AttemptFinalizationWorker.cs` | Overdue attempt scan and restart recovery attempt. |
| Tests | `tests/ExamSphere.Api.Tests/` | Focused rule, access, DTO, seed-data and configuration tests. |

## Authentication and request security

- Login hashes/verifies passwords through ASP.NET Core `PasswordHasher<User>` and returns a signed time-limited JWT.
- JWT bearer middleware validates signature, issuer, audience and lifetime. A DB query in `OnTokenValidated` rejects inactive accounts and tokens whose role no longer matches the account.
- Controllers use role authorization. Services additionally check ownership, student assignment and attempt ownership.
- Login is limited to 5 requests/minute/IP. Monitoring writes are limited to 60 requests/minute per authenticated user/attempt.
- CORS only allows configured origins; the development default is the local Vite origin.
- Exception and model validation responses use ProblemDetails with a trace ID.

## Examination reliability

- `TimeProvider` supplies server time to eligibility, answer, submit and worker code.
- The attempt row stores an authoritative deadline. Individual duration is capped at the scheduled exam end; absent duration defaults to scheduled end.
- Answer save, manual submission, and worker finalization lock the same attempt row inside a transaction using PostgreSQL `SELECT ... FOR UPDATE`.
- A late answer request triggers automatic finalization and returns 409 after the transaction commits, even if the worker has not run yet.
- Unique indexes enforce one attempt per exam/student, one answer per attempt/question, and one result per attempt.
- The worker scans overdue attempts on startup and every five seconds. Live restart recovery still needs PostgreSQL verification.

## Configuration and current limitations

- Local `.env.local` keys use environment-style double underscores. `LocalEnvironmentConfiguration.NormalizeKey` converts them to hierarchical `.NET` configuration paths; real values remain outside Git.
- Development demo seeding is disabled by default, requires explicit local settings and is rejected outside Development. It creates three roles, a subject, ten MCQs and one daily exam, but has not run against a database yet.
- The initial migration is generated but not applied. Current unit tests do not prove PostgreSQL locks, constraints, background recovery, API CRUD or transaction behavior.
- Optional SignalR and AI browser monitoring are not implemented.
