# How to run ExamSphere (development)

The backend targets .NET 10 and the frontend uses Vite. Keep local connection strings and signing keys outside Git.

## PostgreSQL

Follow [the secure local PostgreSQL setup](POSTGRESQL-LOCAL-SETUP.md) to create the dedicated `examsphere_app` role and `examsphere_db`, then configure ignored `backend/.env.local`. The current workspace has already applied the existing EF migration and run the Development seed against PostgreSQL; new clones should follow the steps below. The API and EF design-time factory load this ignored file. Environment variables take precedence. Never commit `.env.local`.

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

Safe placeholder files for the competition documentation checklist are [`backend-env-example.env`](backend-env-example.env) and [`frontend-env-example.env`](frontend-env-example.env).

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

## Troubleshooting

- **PostgreSQL connection refused or timed out:** confirm the local PostgreSQL service is running and listening on port `5432`.
- **Password authentication failed:** check that the `examsphere_app` password in `backend/.env.local` matches the PostgreSQL role password. Do not paste either value into logs or chat.
- **EF migration cannot connect:** run `dotnet tool restore` and `dotnet ef database update` from `backend/` after confirming the database login works.
- **Seeder rejects its settings:** confirm the API environment is `Development`, `Seed__Enabled=true`, the three emails are distinct, and the local demo password has at least 12 characters.
- **Browser cannot reach the API:** confirm the API is at `http://localhost:5080` and that the frontend API URL and `AllowedOrigins` use the matching local addresses.
