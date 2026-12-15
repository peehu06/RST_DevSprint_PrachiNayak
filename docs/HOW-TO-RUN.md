# How to run ExamSphere (development)

The backend targets .NET 10 and the frontend uses Vite. Keep local connection strings and signing keys outside Git.

## PostgreSQL

Follow [the secure local PostgreSQL setup](POSTGRESQL-LOCAL-SETUP.md) to create the dedicated `examsphere_app` role and `examsphere_db`, then configure ignored `backend/.env.local`. Current development credentials are not available to this workspace, so the database and migrations have not yet been applied. The API and EF design-time factory load this ignored file. Environment variables take precedence. Never commit `.env.local`.

## Backend

```powershell
$env:ASPNETCORE_URLS = "http://localhost:5080"
dotnet run --project backend/ExamSphere.Api.csproj
```

The app reads the connection string from `backend/.env.local`; the command above does not put credentials in shell history.

The OpenAPI/Swagger UI is served at `/swagger`. The liveness route is `/api/health`.

## Frontend

```powershell
cd frontend
npm ci
npm run dev
```

The UI calls the API at `http://localhost:5080/api` by default. Set `VITE_API_BASE_URL` in `frontend/.env.local` to use another local URL.

## Build

From the project root run `dotnet build backend/ExamSphere.Api.csproj`; from `frontend/` run `npm run build`.

## Database migration

After creating `examsphere_db` and filling `backend/.env.local`, run from `backend/`:

```powershell
dotnet tool restore
dotnet ef database update
```

## Optional local demo data

Demo seeding is disabled by default and is rejected outside the `Development` environment. To enable it, add local values to `backend/.env.local` (never commit this file):

```text
Seed__Enabled=true
Seed__AdministratorEmail=admin@example.test
Seed__ExaminerEmail=examiner@example.test
Seed__StudentEmail=student@example.test
Seed__DemoPassword=choose-a-strong-local-password
```

After applying the migration, start the API in Development. Seeding creates only missing active accounts with the configured roles, one owned Mathematics subject, ten four-option questions, and one published 30-minute demo exam assigned to the Student. Existing accounts are not reactivated, rerolled, or password-reset. The exam schedule uses the current UTC day. The log reports only completion/counts and never prints passwords or tokens. Disable seeding again with `Seed__Enabled=false` after setup.
