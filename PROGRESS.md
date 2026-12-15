# PROGRESS

**Workspace:** `D:\project`
**Updated:** 2026-12-15, 2:20 PM IST

## Scope and development mode

- All file changes and local commands are confined to `D:\project`. GitHub actions target the user's repository because the user explicitly authorized continued commits/pushes.
- The problem statement permits AI assistance for guidance if the participant understands the code (PDF p. 2). No explicit organizer permission for autonomous AI implementation was found. Work remains guided: milestone explanations are in Hinglish and each milestone includes a short understanding exercise.
- Agent 2 is independently handling backend integration/concurrency/security tests, targeted hardening, database-readiness checks, and further `docs/API-DOCUMENTATION.md` work. This session owns local PostgreSQL setup/migrations/seeding, Postman execution, browser E2E, critical functional fixes, screenshots, and remaining submission docs. Do not edit Agent 2's API docs or shared backend/migration files without coordination.
- Never place real credentials in chat, logs, source, examples, or Git. Use ignored `backend/.env.local` or .NET user secrets/environment variables.

## Competition / repository checks

- Organizer's public Raj School of Technology announcement lists the event on 2026-12-15 at 10:00 AM local: https://in.linkedin.com/company/rajschooltechnology.
- Official problem statement p. 1 specifies an 8-hour development period. The event announcement lists 10:00 AM local, giving a working window of 10:00 AM–6:00 PM IST; protect 5:00–6:00 PM for testing, compliance and submission preparation.
- GitHub API reports `peehu06/RST_DevSprint_PrachiNayak` created at 2026-12-15 05:41:33 UTC (11:11:33 AM IST). PDF metadata creation is 04:58:30 UTC (10:28:30 AM IST), but metadata is not proof of the problem statement release time. Repository name/public status are verified; exact release timestamp remains unverified, so the 24-hour rule is not conclusively verified.
- GitHub collaborator permission endpoint confirms `ricrbhopal` has `write` access as of 2:18 PM IST.
- Six substantive scaffold/feature commits are pushed to `main`; progress-documentation commits are also pushed. Latest implementation commit: `83dba7f` (see `git log` for complete history).

## Environment and database

- Installed: .NET SDK 10.0.100/runtime 10.0.x, Node 26.13.1, npm 11.20.0, Git 2.55.0, GitHub CLI 2.106.1, PostgreSQL client 19.
- PostgreSQL 17 and 19 services report Running; `pg_isready` and `psql` are installed, and port 5432 is listening. `backend/.env.local` now exists as an ignored placeholder template only; no working credentials are configured, `PGPASSWORD` and `ConnectionStrings__DefaultConnection` remain absent, and no database/migration/seed has been applied.
- The current workspace is on `main` at `15fe02f`, matching the fetched `origin/main`. Agent 2's separate worktree changes are not integrated into `main`; keep them isolated until shared-file/migration review and explicit coordination.
- `backend/.env.local` is gitignored and loaded by the API and EF design-time factory. A local PostgreSQL login is needed to create `examsphere_db`, apply migrations, seed demo records, and run PostgreSQL-backed tests. Do not send the password in chat.
- Opt-in Development seeder source now creates three role accounts, one subject, ten MCQs and a daily exam; it has not run, so no seeded records exist. Do not tell judges database workflows are live until credentials, migration and seed/test data have been configured.

## Pushed implementation history

- [x] `fe1ae45` — API/frontend scaffold and startup docs.
- [x] `51d22fb` — relational model/migration, contracts/notices, JWT auth, user/subject/question APIs, and first focused tests.
- [x] `8622b43` — examination management, assignments, eligibility and deadline calculation.
- [x] `60e9a8f` — timed attempts, answer saving, finalization and results.
- [x] `2d21b1a` — monitoring/activity, role dashboards, complete role-based frontend, judge guide, and Postman workflow artifact.
- [x] `83dba7f` — opt-in Development seeder, 10 sample MCQs, dotenv key normalization, setup docs and seed/config tests.
- Scope and progress documentation checkpoints are also pushed; use `git log` for the full history.
- [ ] Postman execution: the 27-request workflow collection and local environment are authored and JSON-parsed; execution is pending PostgreSQL credentials/migration.
- [ ] Current milestone: secure local PostgreSQL role/database setup guide is ready; waiting for the user to create the role/database and confirm the password-authenticated query. API route documentation now exists; browser/API/PostgreSQL verification and screenshots remain pending.
- [ ] Next P0: PostgreSQL migration/seed execution and integration verification, successful login for all three roles, Postman run, actual browser workflow/screenshots and final documentation checks.

## Implemented source

- `API-CONTRACTS.md` defines route, DTO, role, error and timing contracts before interconnected endpoints. `THIRD_PARTY_NOTICES.md` records direct packages/assets and licenses.
- ASP.NET Core API uses controllers/services/DTOs/EF Core/Npgsql. `ApplicationDbContext` and `InitialCreate` model Users, Subjects, Questions/Options, Examinations, ExamQuestions, Assignments, Attempts, Answers, Results and ActivityLogs. Migration is generated but not applied.
- Authentication uses ASP.NET Core `PasswordHasher<User>` and JWT. Protected calls validate JWT signature/issuer/audience/lifetime and query active account/current role. Administrator user management prevents self-deactivation and removal of the last active administrator.
- Administrator and Examiner subject/question APIs enforce ownership. MCQs require four distinct options and one correct answer. Questions are locked once linked to published/attempted exams; archive is soft.
- Administrator and owning Examiner exam APIs create/edit drafts, assign active students, publish/unpublish and calculate totals from stored question marks. First publication or an attempt locks exam content/assignments.
- `ExamRules` uses server `TimeProvider` for eligibility and deadline logic. Deadline is the earlier of scheduled end and start + configured duration; scheduled end is used when duration is absent.
- Student APIs list assigned published exams, start/resume one attempt, return answer-key-safe DTOs, save/clear answers and submit. Attempt row locks and PostgreSQL transactions serialize answer save, submission and worker finalization. Late answers cause automatic finalization and then HTTP 409.
- Evaluation is server-side, unanswered questions score zero, one result per attempt is enforced by a unique index, and students see only their own published results. The hosted worker scans overdue attempts at startup and every five seconds.
- Monitoring endpoints record disclosed browser signals with server receipt time. Student writes are ownership/status checked and rate-limited; staff reads are Administrator/owning-Examiner only. Events are for human review and trigger no automatic penalty.
- Admin/Examiner/Student dashboard services query database counts within role scope; no placeholder metrics are returned.
- React frontend now includes session login, role-specific navigation, admin users, staff subjects/questions, exam creation/assignment/publication, student exam attempts, event notices/review, role dashboards, and result publication/views. The token is kept in tab-scoped `sessionStorage`.
- `JUDGE-PREPARATION.md` explains the actual code, paths/methods, API/database flow, security, test evidence, limitations, Hinglish snippets and demo plan. Keep it updated with each milestone.
- `README.md`, `docs/ARCHITECTURE.md` and `docs/ER-DIAGRAM.md` now reflect the current source, layer flow and EF relationships; they explicitly mark PostgreSQL execution as pending.
- `docs/API-DOCUMENTATION.md` provides the implemented route/role reference and verification boundary; `docs/POSTGRESQL-LOCAL-SETUP.md` gives hidden-prompt role/database setup steps. The API docs, setup guide, `docs/HOW-TO-RUN.md`, and Postman environment consistently use port 5080.
- `postman/ExamSphere.postman_collection.json`, `ExamSphere.postman_environment.json` and `postman/README.md` define a 27-request role workflow and negative cases. JSON parses successfully; Postman execution has not occurred.
- `backend/Program.cs` configures centralized ProblemDetails, Swagger Bearer support, restricted CORS, login rate limit (5/minute/IP), monitoring rate limit (60/minute/user+attempt), `TimeProvider`, and workspace-local Data Protection keys. The Development signing key generated when unset is random per process; production requires a configured key of at least 32 characters.
- `DemoDataSeeder` is opt-in and Development-only. It hashes locally configured passwords and creates 3 users, 1 subject, 10 four-option questions and one daily exam/assignment; it does not reset existing passwords. `.env.local` double-underscore keys are normalized for the .NET configuration provider.

## Actual verification results

- `dotnet build backend/ExamSphere.Api.csproj --no-restore`: passed, 0 warnings and 0 errors after demo-seed/config changes.
- `dotnet test --project tests/ExamSphere.Api.Tests/ExamSphere.Api.Tests.csproj`: passed, 34/34 xUnit v3 tests, including seed definition and dotenv key mapping. A first simultaneous build/test run hit an output DLL file lock; rerunning the tests after the build completed passed.
- `npm run build` in `frontend/`: passed with Vite 8.4.3; 2,238 modules transformed in the latest run.
- `npm run lint` in `frontend/`: passed with no warnings.
- API runtime smoke in Development: `/api/health` returned 200 with `databaseConfigured=false`; `/swagger/v1/swagger.json` returned 200 and includes monitoring/dashboard routes. Anonymous `GET /api/dashboards/admin` and `POST /api/attempts/1/activity` returned 401 with `application/problem+json`.
- Swagger's `StudentOptionResponse` schema has only `id`, `text`, `sortOrder` (verified previously); the unit suite also verifies this DTO has no property named like correctness metadata.
- `ConvertFrom-Json` successfully parsed the collection and environment; 27 requests and 22 environment values were enumerated. This validates syntax only, not the API responses/assertions.
- InitialCreate migration generation/build succeeded. NuGet vulnerability audits previously reported no vulnerable packages.
- Microsoft Edge headless loaded the Vite frontend at 1440x1000; `screenshots/login-pre-database.png` captures the rendered login page. Interactive browser checks confirmed both login inputs are required: empty submit focused Email, and a valid-format example address with empty password focused Password. No login request was submitted, the example address was cleared, and the browser console had no errors. DB/API workflows remain unverified.
- PostgreSQL services and port 5432 are available, but no local connection string/login is configured. Migration application, actual data CRUD, successful login, row lock behavior, concurrent writes/submission, unique-result handling, worker restart recovery, actual monitoring inserts/dashboard counts, full HTTP/Postman workflows and browser E2E remain unverified.
- At 2:20 PM IST, the ignored `.env.local` contains placeholders only; `PGPASSWORD` and `ConnectionStrings__DefaultConnection` are absent, and `pg_isready -h localhost -p 5432` succeeds. Do not read or log secret values when the user fills the file.

## Current blockers / next work

1. User creates local `examsphere_app` and `examsphere_db` following `docs/POSTGRESQL-LOCAL-SETUP.md`, replaces local `.env.local` placeholders, then confirms the credential-protected verification query; keep all passwords/keys out of chat/history/Git.
2. Run the authored Postman collection only after demo data exists; record actual outcomes.
3. Apply the EF migration, run the Development seeder, authenticate all three roles, then verify workflow and browser UI and capture actual screenshots.
4. Confirm the official problem release timestamp with the organizer; GitHub API already confirms `ricrbhopal` has write access.
5. Keep the final competition hour protected for tests, compliance audit and submission.

## Workspace notes

- Some empty, untracked directories remain nested under `backend` from an initial path mistake. They contain no files and are not in Git; shell policy rejected removing them.
- A previous smoke run showed the default Data Protection key store under the user profile. That run was stopped, the external directory was not inspected, and configuration now directs keys to ignored `D:\project\.local\data-protection-keys`.
