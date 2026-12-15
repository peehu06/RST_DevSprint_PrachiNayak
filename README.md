# ExamSphere

ExamSphere is a role-based examination application built for the RST DevSprint. The current source includes Administrator/Examiner/Student workflows for accounts, question banks, scheduled exams, timed attempts, review-only activity logging and results.

## Current verification status

- ASP.NET Core API build: passed, 0 warnings/errors.
- xUnit suite: 34/34 passed.
- React production build and Oxlint: passed.
- Runtime smoke: health and Swagger returned 200; anonymous protected dashboard/monitoring requests returned 401 ProblemDetails.
- Browser smoke: Microsoft Edge rendered the login page; interactive browser checks confirmed required Email and Password validation. The screenshot is below. Authentication and all database-backed UI flows remain unverified until PostgreSQL is initialized.
- PostgreSQL is not configured in the current workspace. The EF migration has not been applied, so database CRUD, seeding, concurrency, Postman and browser end-to-end flows remain unverified.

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

## Screenshot

This is an actual Microsoft Edge render of the login screen before PostgreSQL setup. It confirms the frontend loads; it does not demonstrate successful authentication or a database-backed workflow.

![ExamSphere login screen before PostgreSQL setup](screenshots/login-pre-database.png)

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

Import `postman/ExamSphere.postman_collection.json` and `postman/ExamSphere.postman_environment.json`, select **ExamSphere local**, and follow [Postman setup](postman/README.md). The collection covers the intended role workflow and negative cases, but has not yet been executed because the current workspace has no initialized PostgreSQL database.
