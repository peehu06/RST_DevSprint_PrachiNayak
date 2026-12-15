# ExamSphere

[![CI](https://img.shields.io/github/actions/workflow/status/peehu06/RST_DevSprint_PrachiNayak/ci.yml?branch=main&label=CI)](https://github.com/peehu06/RST_DevSprint_PrachiNayak/actions/workflows/ci.yml)

ExamSphere is a role-based examination application built for the RST DevSprint. The current source includes Administrator/Examiner/Student workflows for accounts, question banks, scheduled exams, timed attempts, review-only activity logging and results.

## Current verification status

- Candidate branch `feature/backend-hardening` includes specialist implementation commit `c7a5bc0` and final review commit `d28e3e3`; its API builds/publishes with zero errors. The existing unit suite passed **34/34**, and the PostgreSQL integration suite passed **12/12** against the isolated `examsphere_backend_hardening_test` database on PostgreSQL 19. Those tests did not connect to or reset the primary database.
- The current frontend passed `npm run build` and `npm run lint`. The candidate API connected to the existing PostgreSQL 17 `examsphere_db`; `/api/health`, `/api/health/ready` and Swagger returned HTTP 200. Fresh Administrator, Examiner and Student logins all succeeded.
- Fresh Newman reruns against the candidate API and PostgreSQL passed: **27/27 requests, 55/55 assertions**, plus **6/6 requests, 10/10 assertions** in the requirements edge-case collection. A first attempt hit the configured login rate limit; the clean rerun after the window cleared passed without failures.
- PostgreSQL integration evidence covers concurrent starts, answer writes and submissions, manual/automatic finalization races, one-result uniqueness, deadline enforcement under row-lock contention, restart recovery, late-answer rejection, authorization isolation, deactivated-account JWT rejection, answer-key confidentiality, monitoring API persistence and readiness failure handling.
- Microsoft Edge previously exercised all three roles and the main examination/result workflow; existing captures are in `screenshots/`. The final manual check for a browser-generated monitoring event is still awaiting user execution. A fresh published exam is prepared for that check; no in-app browser security restriction was bypassed.
- The verified baseline is `88a1979`; the backend hardening history preserves both specialist commits. The exact official problem-statement release timestamp remains unavailable, so the repository's 24-hour rule is unresolved.
- The latest follow-up confirmed all three role logins through the API and HTTP 200 for frontend, liveness and PostgreSQL readiness. The pending browser monitoring check and its limitations are recorded in [FINAL-TEST-REPORT.md](FINAL-TEST-REPORT.md).

See [PROGRESS.md](PROGRESS.md) for the live work log, [REQUIREMENTS-CHECKLIST.md](REQUIREMENTS-CHECKLIST.md) for page-referenced evidence, and [JUDGE-PREPARATION.md](JUDGE-PREPARATION.md) for a code-level walkthrough and demo limitations.

## Stack

- React, Vite, JavaScript, Tailwind CSS, Lucide React
- ASP.NET Core Web API, C#, .NET 10
- PostgreSQL, EF Core, Npgsql
- JWT bearer authentication, Swagger/OpenAPI, Postman, Git/GitHub

## Architecture

```mermaid
flowchart LR
  UI[React role-based UI] -->|JSON + Bearer JWT| API[ASP.NET Core Controllers]
  API --> SVC[Scoped Services]
  SVC --> EF[EF Core ApplicationDbContext]
  EF -->|Npgsql| PG[(PostgreSQL)]
  Worker[AttemptFinalizationWorker] --> SVC
  SVC --> DTO[Response DTO or ProblemDetails]
  DTO --> UI
```

More detail: [architecture and request flow](docs/ARCHITECTURE.md), [ER diagram and constraints](docs/ER-DIAGRAM.md), [API endpoint documentation](docs/API-DOCUMENTATION.md), [secure local PostgreSQL setup](docs/POSTGRESQL-LOCAL-SETUP.md), [API contracts](API-CONTRACTS.md), and [third-party notices](THIRD_PARTY_NOTICES.md).

## API endpoints

The API uses `http://localhost:5080/api`. `POST /auth/login` is public; send the returned token on protected requests as `Authorization: Bearer <accessToken>`. The API checks token signature, issuer, audience and expiry, then confirms the account is active and still has the token's role.

| Area | Main routes |
|---|---|
| Health and authentication | `GET /health`, `GET /health/ready`, `POST /auth/login`, `GET /auth/me` |
| Users | `GET/POST /users`, `GET/PUT /users/{id}`, `POST /users/{id}/activate`, `POST /users/{id}/deactivate` |
| Subjects and questions | `GET/POST /subjects`, `GET/PUT/DELETE /subjects/{id}`, `GET/POST /questions`, `GET/PUT/DELETE /questions/{id}` |
| Exams and assignments | `GET/POST /exams`, `GET/PUT /exams/{id}`, `PUT /exams/{id}/assignments`, `POST /exams/{id}/publish`, `POST /exams/{id}/unpublish` |
| Student workflow | `GET /student/exams`, `POST /exams/{id}/attempts/start`, `GET /attempts/{id}`, `PUT /attempts/{id}/answers/{questionId}`, `POST /attempts/{id}/submit`, `GET /attempts/{id}/result` |
| Results and monitoring | `GET /results`, `POST /results/{id}/publish`, `POST /attempts/{id}/activity`, `GET /exams/{id}/activity` |
| Dashboards | `GET /dashboards/admin`, `GET /dashboards/examiner`, `GET /dashboards/student` |

Login request:

```json
{ "email": "admin@example.test", "password": "<local-demo-password>" }
```

Successful response (token shortened):

```json
{
  "accessToken": "<jwt>",
  "tokenType": "Bearer",
  "expiresAtUtc": "<UTC timestamp>",
  "user": { "id": 1, "fullName": "Demo Administrator", "email": "admin@example.test", "role": "Administrator" }
}
```

All errors use Problem Details JSON. See [the complete API reference](docs/API-DOCUMENTATION.md) and [API contracts](API-CONTRACTS.md) for request/response schemas, role scopes, timing rules and error examples.

## Screenshot

The first image is the pre-database login render. The later images are current PostgreSQL-backed browser screens from the live workflow.

![ExamSphere login screen before PostgreSQL setup](screenshots/login-pre-database.png)

![Administrator dashboard backed by PostgreSQL](screenshots/admin-dashboard.png)

![Student exam attempt with persisted answer state](screenshots/student-answer-saved.png)

![Student resumed an attempt with its saved answer](screenshots/student-attempt-resumed.png)

![Published result visible to the Student](screenshots/student-published-result.png)

## Run locally

Prerequisites: .NET 10 SDK, Node/npm, and PostgreSQL. Keep credentials and signing keys in ignored `backend/.env.local` or .NET user secrets/environment variables. Do not commit populated secrets or Postman environments.

1. Copy `backend/.env.example` to `backend/.env.local`, then fill in a local PostgreSQL connection string and a JWT signing key of at least 32 characters.
2. Create the `examsphere_db` database and apply the EF migration from `backend/`:

   ```powershell
   dotnet tool restore
   dotnet ef database update
   ```

3. Optional: follow [local Development demo seeding instructions](docs/HOW-TO-RUN.md#optional-local-demo-data). Seeding is disabled by default and only allowed in Development.
4. Run the API:

   ```powershell
   $env:ASPNETCORE_URLS = "http://localhost:5080"
   dotnet run --project backend/ExamSphere.Api.csproj
   ```

5. In another terminal run the frontend:

   ```powershell
   cd frontend
   npm ci
   npm run dev
   ```

See the [optional AI webcam monitoring setup and judge demo](docs/AI-WEBCAM-MONITORING.md).

The frontend calls `http://localhost:5080/api` by default. Configure `VITE_API_BASE_URL` in ignored `frontend/.env.local` to change it. Swagger is at `/swagger`; `/api/health` reports process liveness/configuration, while `/api/health/ready` runs a real PostgreSQL `SELECT 1` and reports database readiness.

## Test and build

From the repository root:

```powershell
dotnet build backend/ExamSphere.Api.csproj
dotnet test --project tests/ExamSphere.Api.Tests/ExamSphere.Api.Tests.csproj
```

From `frontend/`:

```powershell
npm run build
npm run lint
```

These unit/build checks do not replace PostgreSQL integration or browser end-to-end tests.

## Postman

Import the [27-request workflow collection](postman/ExamSphere.postman_collection.json) and [local environment template](postman/ExamSphere.postman_environment.json), select **ExamSphere local**, and follow [Postman setup](postman/README.md). Against PostgreSQL, the main collection passed 27 requests and 55 assertions; the six-request [requirements edge-case collection](postman/ExamSphere.requirement-edge-cases.postman_collection.json) passed 10 assertions for repeat submission, one-result persistence and pre-window rejection.

## Development demo accounts

After the optional Development seeder runs, the local accounts are `admin@example.test`, `examiner@example.test` and `student@example.test`. They use the local-only `Seed__DemoPassword` from ignored `backend/.env.local`; the password is deliberately excluded from Git and public documentation.

## Future improvements

Possible next steps include multi-section exams, richer reporting and optional real-time activity updates. Browser monitoring remains best-effort and the recorded signals are for staff review.
