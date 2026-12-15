# PROGRESS

**Workspace:** `D:\project`
**Updated:** 2026-12-15, 1:30 PM IST

## Scope and development mode

- All file changes and local commands are confined to `D:\project`. GitHub actions target the user's repository because the user explicitly authorized continued commits/pushes.
- The problem statement permits AI assistance for guidance if the participant understands the code (PDF p. 2). No explicit organizer permission for autonomous AI implementation was found. Work remains guided: milestone explanations are in Hinglish and each milestone includes a short understanding exercise.
- Never place real credentials in chat, logs, source, examples, or Git. Use ignored `backend/.env.local` or .NET user secrets/environment variables.

## Competition / repository checks

- Organizer's public Raj School of Technology announcement lists the event on 2026-12-15 at 10:00 AM local: https://in.linkedin.com/company/rajschooltechnology.
- Official problem statement p. 1 says the development period is 8 hours, giving 10:00 AM–6:00 PM IST. The final hour, 5:00–6:00 PM, remains reserved for testing, compliance and submission preparation.
- GitHub API reports `peehu06/RST_DevSprint_PrachiNayak` created at 2026-12-15 05:41:33 UTC (11:11:33 AM IST). PDF metadata creation is 04:58:30 UTC (10:28:30 AM IST), but metadata is not proof of the statement release time. Exact release timestamp remains unverified. Ask the organizer/coordinator and compare the official time with repository `created_at`.
- Collaborator listing showed only `peehu06`; `ricrbhopal` was not invited at last check. Manual step: repository Settings > Collaborators and teams > Add people > search `ricrbhopal` > send invitation. Verify in the collaborator list; do not mark complete before confirmation.
- Six substantive scaffold/feature commits are pushed to `main`; progress-documentation commits are also pushed. Latest implementation commit: `83dba7f` (see `git log` for complete history).

## Environment and database

- Installed: .NET SDK 10.0.100/runtime 10.0.x, Node 26.13.1, npm 11.20.0, Git 2.55.0, GitHub CLI 2.106.1, PostgreSQL client 19.
- PostgreSQL 17 and 19 services run and `localhost:5432` accepts connections, but passwordless login probes failed. No database was created and the migration was not applied.
- `backend/.env.local` is gitignored and loaded by the API and EF design-time factory. A local PostgreSQL login is still needed to create `examsphere_db`, apply migrations, seed demo records, and run PostgreSQL-backed tests.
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
- [ ] Next P0: PostgreSQL migration/seed execution and integration verification, Postman run, required screenshots and remaining delivery docs.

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
- PostgreSQL login, migration application, actual data CRUD, successful login, row lock behavior, concurrent writes/submission, unique-result handling, worker restart recovery, actual monitoring inserts/dashboard counts, full HTTP/Postman workflows and browser E2E remain unverified.

## Current blockers / next work

1. Obtain a local PostgreSQL username/password or configure a local secret without exposing it; create the configured DB, apply migrations, run the seed, and run critical PostgreSQL integration checks.
2. Run the authored Postman collection only after demo data exists; record actual outcomes.
3. Verify the opt-in seeder against PostgreSQL; then capture required screenshots and complete remaining README/setup/architecture/delivery documentation.
5. Manually verify official release timestamp and `ricrbhopal` collaborator invitation.
6. Keep the final competition hour protected for tests, compliance audit and submission.

## Workspace notes

- Some empty, untracked directories remain nested under `backend` from an initial path mistake. They contain no files and are not in Git; shell policy rejected removing them.
- A previous smoke run showed the default Data Protection key store under the user profile. That run was stopped, the external directory was not inspected, and configuration now directs keys to ignored `D:\project\.local\data-protection-keys`.
