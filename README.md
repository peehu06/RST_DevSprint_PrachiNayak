# ExamSphere

ExamSphere is an online examination platform for the RST DevSprint .NET competition. It is intended to help administrators manage accounts and subjects, examiners build and schedule assessments, and students complete assigned exams with server-controlled timing and results.

## Project status

Implementation is in progress. See [progress.md](progress.md) for the current work log and [REQUIREMENTS-CHECKLIST.md](REQUIREMENTS-CHECKLIST.md) for page-referenced acceptance criteria. Features remain unchecked until verified.

## Stack

- React, Vite, JavaScript, Tailwind CSS, Lucide React
- ASP.NET Core Web API on .NET 10
- PostgreSQL with Entity Framework Core and Npgsql
- JWT authentication, Swagger/OpenAPI, Postman

The official problem statement allows .NET 8 or .NET 10. .NET 10 is selected because it is installed in the development environment and remains supported; .NET 8 support ended on 2026-11-09. See Microsoft's [support dates](https://learn.microsoft.com/lifecycle/products/microsoft-net-and-net-core).

## Current scaffold

The frontend is in `frontend/`; the ASP.NET API and `ApplicationDbContext` are in `backend/`. PostgreSQL connection and JWT values are read from environment variables and must be provided locally. No real credentials belong in this repository.

## Start the API

In PowerShell, set local values using the keys shown in `backend/.env.example`, then run:

```powershell
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=examsphere_db;Username=postgres;Password=your-local-password"
$env:ASPNETCORE_URLS = "http://localhost:5080"
dotnet run --project backend/ExamSphere.Api.csproj
```

Swagger UI is at `http://localhost:5080/swagger`; the health endpoint is `http://localhost:5080/api/health`. Database migrations and login require the remaining application work and a local PostgreSQL login.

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

The full feature list and delivery requirements are tracked in `REQUIREMENTS-CHECKLIST.md`.
