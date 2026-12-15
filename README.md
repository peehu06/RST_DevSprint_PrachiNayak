# ExamSphere

ExamSphere is a role-based examination application built for the RST DevSprint. The current source includes Administrator/Examiner/Student workflows for accounts, question banks, scheduled exams, timed attempts, review-only activity logging and results.

## Current verification status

- ASP.NET Core build passed in the earlier implementation milestone; the xUnit run passed 34/34 tests. React production build passed again after the favicon fix; Oxlint passed in the earlier milestone.
- PostgreSQL 17 is running locally. The `examsphere_app` role owns `examsphere_db`; EF migration `20261215063249_InitialCreate` applied successfully and the Development seeder created three role accounts, one subject, ten questions and one assigned exam.
- `GET /api/health` returned 200 with PostgreSQL configured. Administrator, Examiner and Student each authenticated, and protected `/api/auth/me` returned the matching role.
- Newman ran the main 27-request workflow against the PostgreSQL-backed API: 27 requests, 55 assertions, zero failures. The six-request edge-case collection also passed all 10 assertions, including duplicate-submit safety and pre-window rejection. A separate one-minute exam verified worker-driven automatic finalization.
- Microsoft Edge browser testing signed in as all three roles and exercised the Student attempt, answer save, submission, Examiner result publication and Student result visibility. Screenshots are in `screenshots/`. The browser run found a missing favicon link; `frontend/index.html` now points to the existing SVG icon, and a follow-up browser check returned the icon with HTTP 200 and no failed resources.
- A fresh Student browser session confirmed the results page displays the same three published results returned by the API, with zero page errors. The current view is captured in `screenshots/student-published-result.png`.
- The separate PostgreSQL integration/concurrency/restart-recovery suite remains with the backend specialist. The official problem-statement release timestamp is unavailable, so the GitHub 24-hour creation rule cannot be conclusively verified.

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
| Authentication | `GET /health`, `POST /auth/login`, `GET /auth/me` |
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

The frontend calls `http://localhost:5080/api` by default. Configure `VITE_API_BASE_URL` in ignored `frontend/.env.local` to change it. Swagger is at `/swagger`, and the liveness route is `/api/health`. The health response's `databaseConfigured` field reports configuration presence; it is not a database connectivity check.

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
