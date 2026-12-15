# Local PostgreSQL setup for ExamSphere

This guide creates a local application role/database and configures ExamSphere without putting passwords in chat, Git, or command-line arguments. It assumes the PostgreSQL server listening on `localhost:5432` is the intended local instance.

## 1. Open an administrator `psql` session

In a local PowerShell or Command Prompt window, run:

```powershell
psql -h localhost -p 5432 -U postgres -d postgres
```

Enter the local PostgreSQL administrator password only in the terminal's hidden password prompt. If `postgres` is not the administrator role for this installation, use the administrator role configured by the installer. The commands below use the `psql` client; pgAdmin users should create the login role and database through its GUI and enter the role password in the role's password field.

## 2. Create a dedicated application role and database

Paste these SQL/psql commands into the administrator `psql` session. The password prompt from `\password` does not echo the value and avoids putting it in SQL history.

```sql
DO $bootstrap$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'examsphere_app') THEN
        EXECUTE 'CREATE ROLE examsphere_app LOGIN';
    END IF;
END
$bootstrap$;

ALTER ROLE examsphere_app LOGIN;
\password examsphere_app

SELECT format('CREATE DATABASE %I OWNER %I', 'examsphere_db', 'examsphere_app')
WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = 'examsphere_db')
\gexec

ALTER DATABASE examsphere_db OWNER TO examsphere_app;
```

At the two hidden prompts from `\password`, enter a strong local password (32 random hexadecimal characters or more is convenient for a connection string). Do not reuse your PostgreSQL administrator password. This role owns only the local development database so EF migrations can create/update its schema.

Exit `psql` with `\q`. Verify the app role in a new terminal; enter the password only at the hidden prompt:

```powershell
psql -h localhost -p 5432 -U examsphere_app -d examsphere_db -W -c "SELECT current_user, current_database();"
```

The command should report `examsphere_app` and `examsphere_db`. If it fails, share only the sanitized error text, never the password.

## 3. Configure the ignored local environment file

This workspace has an ignored `backend/.env.local` template with non-secret placeholders. Replace those placeholders locally. On a fresh clone, create the file from `backend/.env.example`, then use these settings:

```text
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=examsphere_db;Username=examsphere_app;Password=<local-app-role-password>
Jwt__SigningKey=<locally-generated-random-secret-at-least-32-characters>
Seed__Enabled=true
Seed__AdministratorEmail=admin@example.test
Seed__ExaminerEmail=examiner@example.test
Seed__StudentEmail=student@example.test
Seed__DemoPassword=<different-strong-local-demo-password>
```

Generate the JWT signing key locally; do not copy a real key into chat. The three role accounts share the configured demo password, which must be separate from the database password. `.env.local` is ignored by Git. Do not run `git add -f` on it.

## 4. Create schema and demo accounts

From `backend/`, run the existing migration, then start the API in Development with `Seed__Enabled=true`:

```powershell
dotnet tool restore
dotnet ef database update
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://localhost:5080"
dotnet run --project ExamSphere.Api.csproj
```

The API and Postman environment use port `5080`; keeping this setting consistent avoids a false connection failure in the browser and API collection.

The startup seeder creates the configured Administrator, Examiner and Student if missing, then the demo subject, ten questions, assignment and published exam. It does not reset existing passwords. After the seeder reports success, set `Seed__Enabled=false` in `.env.local`; the created records remain in PostgreSQL.

The login emails are the three configured values and the password is `Seed__DemoPassword`. Keep those values local. If startup or migration fails, record the command and sanitized error in `PROGRESS.md` without including connection strings or secrets.

## Verified local state

PostgreSQL 17 is serving this application on `localhost:5432`; the separate PostgreSQL 19 service is unused. The dedicated `examsphere_app` role can log in to `examsphere_db` and is not a superuser. EF Core reports the existing `20261215063249_InitialCreate` migration in the database history. The Development seeder ran successfully and created the three demo roles, one Mathematics subject, ten MCQs, and one published exam assignment. The local `.env.local` now has seeding disabled, a configured JWT signing key, and the PostgreSQL/demo passwords; it remains ignored by Git and its values are not included here.
