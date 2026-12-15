# PROGRESS

**Workspace:** `D:\project`
**Updated:** 2026-12-15, 3:20 PM IST

## Scope and development mode

- All file changes and local commands are confined to `D:\project`. GitHub actions target the user's repository because the user explicitly authorized continued commits/pushes.
- The problem statement permits AI assistance for guidance if the participant understands the code (PDF p. 2). No explicit organizer permission for autonomous AI implementation was found. Work remains in guided development mode. The user has requested English-only explanations and exercises.
- Agent 2 is independently handling backend integration/concurrency/security tests, targeted hardening, database-readiness checks, and further `docs/API-DOCUMENTATION.md` work. This session owns local PostgreSQL setup/migrations/seeding, Postman execution, browser E2E, critical functional fixes, screenshots, and remaining submission docs. Do not edit Agent 2's API docs or shared backend/migration files without coordination.
- Never place real credentials in chat, logs, source, examples, or Git. Use ignored `backend/.env.local` or .NET user secrets/environment variables.

## Competition / repository checks

- Organizer's public Raj School of Technology announcement lists the event on 2026-12-15 at 10:00 AM local: https://in.linkedin.com/company/rajschooltechnology.
- Official problem statement p. 1 specifies an 8-hour development period. The event announcement lists 10:00 AM local, giving a working window of 10:00 AM–6:00 PM IST; protect 5:00–6:00 PM for testing, compliance and submission preparation.
- GitHub API reports `peehu06/RST_DevSprint_PrachiNayak` created at 2026-12-15 05:41:33 UTC (11:11:33 AM IST). PDF metadata creation is 04:58:30 UTC (10:28:30 AM IST), but metadata is not proof of the problem statement release time. Repository name/public status are verified; exact release timestamp remains unverified, so the 24-hour rule is not conclusively verified.
- GitHub collaborator permission endpoint was rechecked after the latest push; `ricrbhopal` still has `write` access at 3:19 PM IST.
- Six substantive scaffold/feature commits are pushed to `main`; latest feature milestone commit is `83dba7f`. Browser verification, current screenshots, the favicon fix and refreshed evidence docs were pushed in `29a4eb5` (see `git log` for complete history).

## Environment and database

- PostgreSQL 17 is the application server on localhost:5432; the PostgreSQL 19 service is present but unused. pgAdmin connects to the PostgreSQL 17 server as the local postgres administrator.
- Created the least-privilege application role examsphere_app and database examsphere_db. PostgreSQL reports the database owner as examsphere_app, can-login=true, superuser=false, create-database=false and create-role=false.
- Applied migration 20261215063249_InitialCreate with EF Core 10.0.15. The design-time connection came from ignored backend/.env.local; the migration command built the API and completed successfully.
- Started the existing API in Development at http://localhost:5080. The Development demo seeder reported 3 role accounts, 1 subject, 10 questions and 1 exam in PostgreSQL.
- The ignored backend/.env.local is configured locally with the PostgreSQL app password and a separate demo password. Values were not printed or added to Git. Jwt:SigningKey is blank; existing Development startup creates a process-local random signing key.
- A workspace-local EF tool was used because the global EF 8 apphost could not find its required runtime. EF 10.0.15 ran using the installed .NET 10 runtime with command-scoped roll-forward settings; no machine-wide setting changed.
- The database also has local Postman workflow data from the successful and earlier diagnostic runs; it is a Development/test database.
## Pushed implementation history

- [x] `fe1ae45` — API/frontend scaffold and startup docs.
- [x] `51d22fb` — relational model/migration, contracts/notices, JWT auth, user/subject/question APIs, and first focused tests.
- [x] `8622b43` — examination management, assignments, eligibility and deadline calculation.
- [x] `60e9a8f` — timed attempts, answer saving, finalization and results.
- [x] `2d21b1a` — monitoring/activity, role dashboards, complete role-based frontend, judge guide, and Postman workflow artifact.
- [x] `83dba7f` — opt-in Development seeder, 10 sample MCQs, dotenv key normalization, setup docs and seed/config tests.
- Scope and progress documentation checkpoints are also pushed; use `git log` for the full history.
- [x] Postman execution: 27 requests and 55 assertions passed against the Development API and PostgreSQL; see actual outcomes below.
- [x] PostgreSQL readiness: app role/database created, InitialCreate applied, Development demo seeder completed, and Administrator/Examiner/Student login plus `/api/auth/me` roles verified.
- [x] Browser workflow: Edge signed in as all three roles, checked role-specific pages, and completed the seeded Student exam, persisted answer, submission, Examiner result publication and Student result visibility. Current screenshots are in `screenshots/`.
- [ ] Next P0: execute the separate six-request Postman edge-case collection, complete remaining documentation/compliance checks, and review Agent 2 integration/security evidence.

## Implemented source

- `API-CONTRACTS.md` defines route, DTO, role, error and timing contracts before interconnected endpoints. `THIRD_PARTY_NOTICES.md` records direct packages/assets and licenses.
- ASP.NET Core API uses controllers/services/DTOs/EF Core/Npgsql. `ApplicationDbContext` and `InitialCreate` model Users, Subjects, Questions/Options, Examinations, ExamQuestions, Assignments, Attempts, Answers, Results and ActivityLogs. InitialCreate migration is applied to the local PostgreSQL database.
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
- `README.md`, `docs/ARCHITECTURE.md` and `docs/ER-DIAGRAM.md` describe the source, layer flow and EF relationships. README now records PostgreSQL and main workflow verification plus current screenshots.
- `docs/API-DOCUMENTATION.md` provides the implemented route/role reference and verification boundary; `docs/POSTGRESQL-LOCAL-SETUP.md` gives hidden-prompt role/database setup steps. The API docs, setup guide, `docs/HOW-TO-RUN.md`, and Postman environment consistently use port 5080.
- `postman/ExamSphere.postman_collection.json`, `ExamSphere.postman_environment.json` and `postman/README.md` define a 27-request role workflow and negative cases. Newman completed the main workflow with 27 requests, 55 assertions and zero failures. The separate six-request edge-case collection remains pending.
- `backend/Program.cs` configures centralized ProblemDetails, Swagger Bearer support, restricted CORS, login rate limit (5/minute/IP), monitoring rate limit (60/minute/user+attempt), `TimeProvider`, and workspace-local Data Protection keys. The Development signing key generated when unset is random per process; production requires a configured key of at least 32 characters.
- `DemoDataSeeder` is opt-in and Development-only. It hashes locally configured passwords and creates 3 users, 1 subject, 10 four-option questions and one daily exam/assignment; it does not reset existing passwords. `.env.local` double-underscore keys are normalized for the .NET configuration provider.

## Actual verification results

- EF Core migration: EF 10.0.15 built the API and applied 20261215063249_InitialCreate successfully to examsphere_db. The database is owned by examsphere_app; the application role can log in and is not a superuser.
- Development startup and seed: API started at http://localhost:5080 with ASPNETCORE_ENVIRONMENT=Development. The existing seeder logged “3 role accounts, 1 subject, 10 questions and 1 exam.”
- Health: GET /api/health returned 200 with status=ok and databaseConfigured=true.
- Role authentication: Administrator, Examiner and Student each logged in successfully using local seed configuration. A protected GET /api/auth/me returned the matching role for each. Tokens and passwords were kept out of output.
- Newman/Postman main collection: 27/27 requests executed, 55/55 assertions passed, 0 failures. This covered account creation and login, subject and MCQ creation, scheduled exam creation/assignment/publication, attempt start and deadline, student answer confidentiality, invalid cross-question option rejection, answer save, activity recording/review, submission, zero score for an unanswered question, result publication/visibility, 403 role denial and anonymous 401.
- Postman collection defect fixed: three requests contained duplicate JSON event keys, which caused the pre-request script to be discarded. Merged the pre-request and test events; the final Newman run reports 3 pre-request scripts executed with 0 failures. An earlier run also used a temporary baseUrl without /api and returned 404; the final run used the documented API base URL.
- Build/unit evidence: backend build and 34/34 xUnit tests passed in the earlier implementation milestone; Oxlint also passed earlier. After linking the SVG favicon, `npm run build` passed again with Vite 8.4.3 (2,238 modules, zero errors).
- Browser verification: Microsoft Edge completed Administrator dashboard/user view, Examiner dashboard/content/exam/results views, and Student dashboard/exam list/attempt/answer save/submission/published-result views. The Student attempt was resumed from persisted PostgreSQL state; the UI showed one saved answer, a second answer saved through the UI, and the result was published and visible. Screenshots include `admin-dashboard.png`, `admin-users.png`, `examiner-content.png`, `student-answer-saved.png`, `student-submission.png`, `examiner-published-result.png` and `student-published-result.png`.
- Browser run follow-up: the console 404 was the browser's automatic `/favicon.ico` request because the existing `/favicon.svg` was not linked. Added the icon link in `frontend/index.html`; Edge then returned `/favicon.svg` with HTTP 200 and the page had zero failed resources. Repeated browser logins returned the expected HTTP 429 with `Retry-After: 60`; automation waited and retried.
- Agent 2 owns PostgreSQL integration/concurrency/security suite and further API documentation. This session has not edited those backend files or docs/API-DOCUMENTATION.md.
- The GitHub collaborator `ricrbhopal` was previously verified with write permission. The exact official problem-statement release time is still not independently confirmed, so the 24-hour repository rule remains unresolved.
## Current blockers / next work

1. Run the separate six-request Postman edge-case collection and record its actual outcome.
2. Finish required documentation and GitHub/PDF compliance review. `ricrbhopal` write access is verified; the exact problem release timestamp remains unknown, so the 24-hour comparison cannot yet be confirmed.
3. Review Agent 2's isolated integration/security tests and refreshed API documentation before integrating any shared backend files or migrations.
4. Keep the final competition hour protected for testing, compliance review and submission preparation.
## Workspace notes

- Some empty, untracked directories remain nested under `backend` from an initial path mistake. They contain no files and are not in Git; shell policy rejected removing them.
- A previous smoke run showed the default Data Protection key store under the user profile. That run was stopped, the external directory was not inspected, and configuration now directs keys to ignored `D:\project\.local\data-protection-keys`.
