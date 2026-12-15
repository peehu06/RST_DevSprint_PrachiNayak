# ExamSphere

ExamSphere is an online examination platform for the RST DevSprint .NET competition. It is intended to help administrators manage accounts and subjects, examiners build and schedule assessments, and students complete assigned exams with server-controlled timing and results.

## Project status

Implementation is in progress. See [PROGRESS.md](PROGRESS.md) for the current work log and [REQUIREMENTS-CHECKLIST.md](REQUIREMENTS-CHECKLIST.md) for page-referenced acceptance criteria. Features remain unchecked until verified.

## Stack

- React, Vite, JavaScript, Tailwind CSS, Lucide React
- ASP.NET Core Web API on .NET 10
- PostgreSQL with Entity Framework Core and Npgsql
- JWT authentication, Swagger/OpenAPI, Postman

The official problem statement allows .NET 8 or .NET 10. .NET 10 is selected because it is installed in the development environment and remains supported; .NET 8 support ended on 2026-11-09. See Microsoft's [support dates](https://learn.microsoft.com/lifecycle/products/microsoft-net-and-net-core).

## Current scaffold

The frontend is in `frontend/`; the ASP.NET API and `ApplicationDbContext` are in `backend/`. PostgreSQL connection and JWT values are read from environment variables and must be provided locally. No real credentials belong in this repository.

## Configure and start the API

Copy `backend/.env.example` to `backend/.env.local` and fill in local PostgreSQL credentials and a strong JWT key. `.env.local` is ignored by Git and loaded by the API and EF tooling. The database must be created locally before applying migrations.

```powershell
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=examsphere_db;Username=postgres;Password=your-local-password"
$env:ASPNETCORE_URLS = "http://localhost:5080"
dotnet run --project backend/ExamSphere.Api.csproj
```

Swagger UI is at `http://localhost:5080/swagger`; the health endpoint is `http://localhost:5080/api/health`. Authentication, management, exam scheduling, student attempt, and result APIs are implemented, but require a working PostgreSQL database for end-to-end verification. The student UI, monitoring, dashboards, and Postman collection are still pending.

After creating `examsphere_db`, apply the checked-in EF migration from `backend/` with `dotnet tool restore` and `dotnet ef database update`.

## Start the frontend

```powershell
cd frontend
npm ci
npm run dev
```

The Vite app reads `VITE_API_BASE_URL` from `frontend/.env.local` if present; otherwise it checks `http://localhost:5080/api`.

## Build commands

```powershell
dotnet build backend/ExamSphere.Api.csproj
cd frontend
npm run build
```

## Run the current unit tests

The test project uses xUnit v3 with the .NET 10 Microsoft Testing Platform runner configured in `global.json`:

```powershell
dotnet test --project tests/ExamSphere.Api.Tests/ExamSphere.Api.Tests.csproj
```

The focused unit tests do not replace PostgreSQL integration tests; those require a configured local database.

The full feature list and delivery requirements are tracked in `REQUIREMENTS-CHECKLIST.md`.
