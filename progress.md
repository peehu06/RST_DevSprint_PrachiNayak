# Progress

**Workspace:** `D:\project`  
**Last updated:** 2026-12-15 (Asia/Kolkata)

## Scope boundary

All project reads, writes, and commands are restricted to `D:\project`. Keep source, generated files, and this work log here. Do not inspect or modify other projects or databases.

## Requirements and design

- [x] Read both supplied prompts and extract the official problem statement (PDF pp. 1–14; p. 15 has no extractable text).
- [x] Keep `D:\project` as the project boundary.
- [x] Create `REQUIREMENTS-CHECKLIST.md` with PDF page references; feature items stay unchecked until verified.
- [x] Choose .NET 10, which the official PDF permits and which is installed/supported here. .NET 8 support ended 2026-11-09 (Microsoft lifecycle: https://learn.microsoft.com/lifecycle/products/microsoft-net-and-net-core).

## Environment and external project state

- GitHub CLI account: `peehu06`; intended public repo: https://github.com/peehu06/RST_DevSprint_PrachiNayak.
- GitHub collaborator listing currently shows only `peehu06`; organizer `ricrbhopal` still needs to be invited in repository settings.
- Installed: .NET SDK 10.0.100/runtime 10.0.x; Node 26.13.1; npm 11.20.0; Git 2.55.0; GitHub CLI 2.106.1; PostgreSQL client 19.
- PostgreSQL 17 and 19 services run; `localhost:5432` is accepting connections. Both passwordless login probes failed. Database creation, migrations, and DB-backed features await local credentials.

## Git milestones

- [x] Commit 1: requirements and project scope — `0606ecd`, pushed to `main`.
- [x] Commit 2: API/frontend scaffold, PostgreSQL provider configuration, and startup docs.
- [ ] Commit 3: authentication, roles, user/subject/question APIs.
- [ ] Commit 4: exam scheduling, assignments, answer persistence, and automatic finalization.
- [ ] Commit 5: student workflow, results, browser activity, dashboards.
- [ ] Commit 6: API docs, Postman collection, setup/viva docs, and final verification.

## Implemented

- ASP.NET Core API on .NET 10 with Swagger UI, CORS for Vite, Problem Details error handling, `/api/health`, and an EF Core `ApplicationDbContext` configured for PostgreSQL.
- React 19/Vite 8 frontend with Tailwind CSS 4 and Lucide React. The initial page makes a real health request and does not display fake statistics.
- Environment examples contain placeholders only; root Git ignore rules exclude local environment files, build outputs, the input prompts, and official PDF.
- Root `README.md` and `docs/HOW-TO-RUN.md` describe scaffold setup and known unfinished DB steps.

## Verification

- [x] Backend build: `dotnet build backend/ExamSphere.Api.csproj` — passed with 0 warnings and 0 errors.
- [x] Frontend build: `npm run build` — passed with Vite 8.4.3.\n- [x] Frontend lint: `npm run lint` — passed.
- [x] NuGet vulnerability audit — no vulnerable packages after pinning patched `Microsoft.Bcl.Cryptography` 10.0.16.
- [x] Runtime smoke: `/api/health` returned `status=ok`, `databaseConfigured=false`; Swagger UI returned HTTP 200.
- [ ] Database login/migrations and feature-level checks await local PostgreSQL credentials.

## Workspace note

An initial directory-creation command ran relative to `backend`, leaving several empty, untracked directories nested under `backend\backend`, `backend\frontend`, and `backend\docs`/`postman`/`screenshots`. A removal command was rejected by shell policy; those folders contain no files and are outside the tracked source. Intended project files are under root `backend`, `frontend`, `docs`, and `postman`.

