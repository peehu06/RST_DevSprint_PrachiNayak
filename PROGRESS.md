# PROGRESS

**Workspace:** `D:\project`
**Updated:** 2026-12-15, 5:05 PM IST

## Scope and development mode

- All file changes and local commands are confined to `D:\project`. GitHub actions target the user's repository because the user explicitly authorized continued commits/pushes.
- The problem statement permits AI assistance for guidance if the participant understands the code (PDF p. 2). Work has stayed within that policy; important C# and .NET steps are explained in simple English.
- Agent 1's verified implementation at `88a1979` on `main` is the stable fallback. This session owns final backend hardening on `feature/backend-hardening`; it will not merge or push to `main`.
- Never place real credentials in chat, logs, source, examples, or Git. Use ignored `backend/.env.local` or .NET user secrets/environment variables.

## Competition / repository checks

- Organizer's [public Raj School of Technology announcement](https://in.linkedin.com/company/rajschooloftechnology) lists the event on 2026-12-15 at 10:00 AM local.
- Official problem statement p. 1 specifies an 8-hour development period. The event announcement lists 10:00 AM local, giving a working window of 10:00 AM–6:00 PM IST; protect 5:00–6:00 PM for testing, compliance and submission preparation.
- `RST_DevSprint_Problem_Statement.pdf` remains present and unchanged in the workspace. The existing root `.gitignore` excludes it from Git; no requirement text or PDF content was modified.
- GitHub API reports `peehu06/RST_DevSprint_PrachiNayak` created at 2026-12-15 05:41:33 UTC (11:11:33 AM IST). PDF metadata creation is 04:58:30 UTC (10:28:30 AM IST), but metadata is not proof of the problem statement release time. Repository name/public status are verified; exact release timestamp remains unverified, so the 24-hour rule is not conclusively verified.
- GitHub collaborator permission endpoint reported `write` access for `ricrbhopal` at 3:19 PM IST.
- Six substantive scaffold/feature commits are pushed to `main`; latest feature milestone commit is `83dba7f`. Browser verification, current screenshots, the favicon fix and refreshed evidence docs were pushed in `29a4eb5` (see `git log` for complete history).

## Environment and database

- PostgreSQL 17 on localhost:5432 remains the application server for `examsphere_db`. PostgreSQL 19 was used only for a separate loopback-only hardening test cluster and the dedicated `examsphere_backend_hardening_test` database. `examsphere_db` was not reset or used by the new integration tests.
- Created the least-privilege application role examsphere_app and database examsphere_db. PostgreSQL reports the database owner as examsphere_app, can-login=true, superuser=false, create-database=false and create-role=false.
- Applied migration 20261215063249_InitialCreate with EF Core 10.0.15. The design-time connection came from ignored backend/.env.local; the migration command built the API and completed successfully.
- Started the existing API in Development at http://localhost:5080. The Development demo seeder reported 3 role accounts, 1 subject, 10 questions and 1 exam in PostgreSQL.
- The ignored `backend/.env.local` contains the local PostgreSQL and demo passwords plus a separately generated JWT signing key. Values were not printed or added to Git. Development seeding is disabled after its successful run.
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
- Stable fallback: `main` remains at Agent 1's verified commit `88a1979`; backend hardening is isolated on `feature/backend-hardening`.
- [x] Backend hardening committed as `bce2c08` (`feat: harden PostgreSQL examination operations`); the handoff and evidence closeout are committed in the following feature-branch documentation commit. `main` remains unchanged.
- [x] Postman execution: 27 requests and 55 assertions passed against the Development API and PostgreSQL; see actual outcomes below.
- [x] PostgreSQL readiness: app role/database created, InitialCreate applied, Development demo seeder completed, and Administrator/Examiner/Student login plus `/api/auth/me` roles verified.
- [x] Browser workflow: Edge signed in as all three roles, checked role-specific pages, and completed the seeded Student exam, persisted answer, submission, Examiner result publication and Student result visibility. Current screenshots are in `screenshots/`.
- [x] Postman PDF edge cases: six requests and ten assertions passed, including repeat-submit safety, one-result persistence and pre-window rejection.
- [x] Student result UI follow-up: fresh Edge login displayed the same three published results returned by `/api/results`; there were zero page errors and the Student screenshot was refreshed.
- [x] Documentation review: API, run, PostgreSQL and Postman docs include the real setup/run evidence; all 113 local Markdown links resolve, all three Postman JSON files parse, and `git diff --check` passes.
- [x] Final secret scan: current worktree has no production credentials, JWTs, private keys, local environment files or database dumps tracked. The scanner found one synthetic test-fixture password in the earlier specialist commit history; the current integration fixture now generates a random per-process value. The historical commit is preserved and will not be rewritten. `.env.local` and `.local` remain ignored; Postman template password/token values are empty.
- [ ] Remaining evidence: exact official problem-statement release timestamp is still unavailable. A manual Microsoft Edge browser-generated monitoring-event check is awaiting the participant; API-level monitoring persistence passed. The saved/managed ChatGPT in-app browser restriction remains respected.

## Final integration candidate verification

- `git fetch origin` confirmed clean `main` at `88a1979` and clean `feature/backend-hardening` at `c7a5bc0`, exactly two commits ahead and zero behind. The two specialist commits `bce2c08` and `c7a5bc0` are preserved. No merge, main push, reset or branch rewrite was performed.
- Final review/evidence commit `d28e3e3` is now pushed to `origin/feature/backend-hardening`; it preserves both specialist commits. The refreshed remote comparison is clean: main `88a1979`, feature `d28e3e3`, three commits ahead and zero behind. No merge or main push has been made.
- Candidate API publish/build completed with zero errors. Existing xUnit suite: **34/34 passed**. Real PostgreSQL integration suite: **12/12 passed** on isolated PostgreSQL 19 database `examsphere_backend_hardening_test`; `examsphere_db` was not used by those destructive tests.
- After removing the fixed integration-fixture test password, the integration project rebuilt with **0 errors and 32 non-blocking xUnit1051 cancellation-token analyzer warnings**; the full 12-test run still passed. Unit report confirms 34/34, zero failures/errors/skips.
- Frontend `npm run build` and `npm run lint` both passed. On candidate API port 5081, PostgreSQL 17 readiness, liveness and Swagger returned HTTP 200; fresh Administrator, Examiner and Student authentication all succeeded.
- Fresh Newman reruns against the candidate API and PostgreSQL passed: **27/27 requests, 55/55 assertions** and **6/6 requests, 10/10 assertions**, with zero request/assertion failures. An initial rerun reached the configured login rate limit; the subsequent clean run passed.
- A new published exam, `Monitoring event verification 20261215-111810` (exam 12), was created through the candidate API and assigned to the seeded Student solely to support the requested manual Edge monitoring check. No database reset was performed.
- Manual browser-generated event persistence is not yet verified. The participant has not completed the Edge check. The official problem-statement release timestamp also remains unresolved.
- The final secret scan caveat is a non-production integration-test password in reachable specialist commit history. Removing that historical object would require rewriting a preserved commit; the current source no longer contains a fixed test password.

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
- `docs/API-DOCUMENTATION.md` provides the implemented route/role reference and actual PostgreSQL/Newman outcomes; `docs/POSTGRESQL-LOCAL-SETUP.md` gives password-safe role/database setup steps. The API docs, setup guide, `docs/HOW-TO-RUN.md`, and Postman environment consistently use port 5080.
- The primary Newman collection passed 27 requests and 55 assertions. The six-request edge-case collection passed ten assertions for repeat submission, one result per attempt and pre-window rejection.
- `backend/Program.cs` configures centralized ProblemDetails, Swagger Bearer support, restricted CORS, login rate limit (5/minute/IP), monitoring rate limit (60/minute/user+attempt), `TimeProvider`, and workspace-local Data Protection keys. The Development signing key generated when unset is random per process; production requires a configured key of at least 32 characters.
- `DemoDataSeeder` is opt-in and Development-only. It hashes locally configured passwords and creates 3 users, 1 subject, 10 four-option questions and one daily exam/assignment; it does not reset existing passwords. `.env.local` double-underscore keys are normalized for the .NET configuration provider.

## Actual verification results

- EF Core migration: EF 10.0.15 built the API and applied 20261215063249_InitialCreate successfully to examsphere_db. The database is owned by examsphere_app; the application role can log in and is not a superuser.
- Development startup and seed: API started at http://localhost:5080 with ASPNETCORE_ENVIRONMENT=Development. The existing seeder logged “3 role accounts, 1 subject, 10 questions and 1 exam.”
- Health: GET /api/health returned 200 with status=ok and databaseConfigured=true.
- Role authentication: Administrator, Examiner and Student each logged in successfully using local seed configuration. A protected GET /api/auth/me returned the matching role for each. Tokens and passwords were kept out of output.
- Newman/Postman main collection: 27/27 requests executed, 55/55 assertions passed, 0 failures. This covered account creation and login, subject and MCQ creation, scheduled exam creation/assignment/publication, attempt start and deadline, student answer confidentiality, invalid cross-question option rejection, answer save, activity recording/review, submission, zero score for an unanswered question, result publication/visibility, 403 role denial and anonymous 401.
- The supplementary collection initially discarded its scheduled-date pre-request because one item had duplicate JSON `event` keys. After merging the events, the pre-request ran and all ten assertions passed. An earlier diagnostic run used a base URL without `/api`; the successful main run used the documented URL.
- Automatic finalization: a one-minute exam started through the API and was finalized by the running background worker. The Examiner received one `Automatic` result; its unanswered question scored zero.
- Build/unit evidence: backend build and 34/34 xUnit tests passed in the earlier implementation milestone; Oxlint also passed earlier. After linking the SVG favicon, `npm run build` passed again with Vite 8.4.3 (2,238 modules, zero errors).
- Browser verification: Microsoft Edge completed Administrator dashboard/user view, Examiner dashboard/content/exam/results views, and Student dashboard/exam list/attempt/answer save/submission/published-result views. The Student attempt was resumed from persisted PostgreSQL state; the UI showed one saved answer, a second answer saved through the UI, and the result was published and visible. Screenshots include `admin-dashboard.png`, `admin-users.png`, `examiner-content.png`, `student-answer-saved.png`, `student-attempt-resumed.png`, `student-submission.png`, `examiner-published-result.png` and `student-published-result.png`.
- Student results follow-up: a fresh Edge session signed in as the Student, received three published result records from `/api/results`, displayed the same three rows in “My results”, and reported zero page errors. Refreshed `screenshots/student-published-result.png` from that browser state.
- Browser run follow-up: the console 404 was the browser's automatic `/favicon.ico` request because the existing `/favicon.svg` was not linked. Added the icon link in `frontend/index.html`; Edge then returned `/favicon.svg` with HTTP 200 and the page had zero failed resources. Repeated browser logins returned the expected HTTP 429 with `Retry-After: 60`; automation waited and retried.
- PostgreSQL hardening verification ran against the isolated `examsphere_backend_hardening_test` database: **12/12 integration tests passed**, including concurrency, lock contention, restart recovery, authorization, answer confidentiality, monitoring API persistence and PostgreSQL readiness success/failure. Existing unit tests passed **34/34**. No migration was needed.
- API build/publish completed with **0 errors**. EF reported a multiple-collection join warning on examination start before the query was changed to `AsSplitQuery` to avoid a large joined result.
- The monitoring persistence test posted a `TabHidden` event through the real API and verified the PostgreSQL row and server receipt time. A trusted browser-generated context-menu event was not verified because the saved/managed in-app browser origin gate remained blocking after the user approved the exact origin; no alternate browser path was attempted.
- The GitHub collaborator `ricrbhopal` was previously verified with write permission. The exact official problem-statement release time is still not independently confirmed, so the 24-hour repository rule remains unresolved.
## Current blockers / next work

1. The exact official problem-statement release timestamp is unavailable. Public repository status, meaningful commit history and organizer write access are verified, but the 24-hour creation rule remains unresolved.
2. The manual Edge browser-generated monitoring-event check remains pending. The backend API persistence path is verified separately; the saved/managed ChatGPT in-app browser restriction is not bypassed.
## Workspace notes

- Some empty, untracked directories remain nested under `backend` from an initial path mistake. They contain no files and are not in Git; shell policy rejected removing them.
- A previous smoke run showed the default Data Protection key store under the user profile. That run was stopped, the external directory was not inspected, and configuration now directs keys to ignored `D:\project\.local\data-protection-keys`.
