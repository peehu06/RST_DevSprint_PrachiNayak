# PROGRESS

**Workspace:** `D:\project`
**Updated:** 2026-12-15, 12:55 PM IST

## Scope and development mode

- All project files and commands stay within `D:\project`; GitHub pushes to the participant's named repo are authorized by the participant's request.
- The problem statement permits AI assistance for guidance if the participant understands the code (PDF p. 2). No separate organizer authorization for autonomous AI implementation was found. Continue in guided mode: explain each milestone in simple Hinglish and provide a short code-understanding exercise.
- Never place real credentials in chat, logs, source, examples, or Git. Use ignored `backend/.env.local` or local environment variables.

## Competition/compliance verification

- Organizer's public Raj School of Technology announcement lists the event on 2026-12-15 at 10:00 AM at Minal Mall, Bhopal: https://in.linkedin.com/company/rajschooloftechnology.
- Official problem statement p. 1 says development time is 8 hours, giving a 10:00 AM–6:00 PM IST window. At 12:55 PM IST, that window is open. Keep 5:00–6:00 PM for testing, compliance, and submission preparation.
- GitHub API reports `peehu06/RST_DevSprint_PrachiNayak` created at 2026-12-15 05:41:33 UTC (11:11:33 AM IST). PDF metadata creation is 04:58:30 UTC (10:28:30 AM IST); metadata time is not proof of statement release. The exact official release timestamp was not found, so creation-within-24-hours remains unverified.
- Manual step: ask the organizer/coordinator for the exact statement release timestamp and compare it with GitHub repository `created_at` from `GET /repos/peehu06/RST_DevSprint_PrachiNayak`.
- GitHub collaborator listing currently shows only `peehu06`; `ricrbhopal` is not invited. Manual step: repo Settings > Collaborators and teams > Add people > search `ricrbhopal` > send invitation. Do not mark verified until visible in the collaborator list.

## Environment and database

- Installed: .NET SDK 10.0.100/runtime 10.0.x, Node 26.13.1, npm 11.20.0, Git 2.55.0, GitHub CLI 2.106.1, PostgreSQL client 19.
- PostgreSQL 17 and 19 services run; `localhost:5432` accepts connections. Passwordless login probes failed; no database has been created and no migration has been applied.
- `.NET 10` is permitted by PDF p. 6 and supported by the installed environment. Microsoft lists .NET 8 support ending 2026-11-09: https://learn.microsoft.com/lifecycle/products/microsoft-net-and-net-core.
- `backend/.env.local` is gitignored and loaded by the API and EF design-time factory. A local PostgreSQL login is still needed to create `examsphere_db`, apply the migration, seed data, and run DB-backed checks.

## Git commits

- [x] `0606ecd` — requirements and project scope; pushed to `main`.
- [x] `fe1ae45` — API/frontend scaffold and startup docs; pushed to `main`.
- [x] `51d22fb` — relational model/migration, API contracts/notices, JWT auth, user/subject/question APIs, and first focused tests; pushed to `main`.
- [x] `8622b43` — examination management, assignments, eligibility rules, and authoritative deadline calculation; pushed to `main`.
- [x] `60e9a8f` — student exam list, attempt start/resume, answer saving, transactional submission/finalization, and results; pushed to `main`.
- [ ] Next P0 milestone: student-facing exam workflow, monitoring, role dashboards, Postman collection, and end-to-end preparation.

## Implemented code

- `API-CONTRACTS.md` defines routes, DTOs, roles, error format, and timing/concurrency guarantees before interconnected feature endpoints.
- `THIRD_PARTY_NOTICES.md` records direct dependencies/assets and licenses.
- EF entities for users, subjects, questions/options, exams/assignments/questions, attempts/answers, results, activity logs; `InitialCreate` migration generated (not applied).
- JWT login uses ASP.NET Core `PasswordHasher<User>`. Administrator-only user management supports create/update/activate/deactivate and protects the last active administrator.
- Administrator and examiner subject/question APIs enforce ownership. MCQs validate exactly four distinct options and one correct option. Questions are locked once an exam is published or attempted; archive is soft.
- Administrator and owning Examiner exam endpoints support draft configuration, question membership/order, active student assignments, publish/unpublish, and ownership filtering. Publishing checks the subject, question validity, schedule, marks, and active assignments; exam content/assignments stay locked after first publication or an attempt.
- `ExamRules` calculates deadlines as the earlier of schedule end or start plus optional duration, with schedule end as the default, and checks publication, assignment, start/end, and late-answer boundaries. The attempt service uses these rules at start and answer save.
- Student endpoints now list only assigned published exams, start or resume one attempt, return answer-key-safe questions/options, save or clear answers, and submit idempotently. Attempt-row locks and PostgreSQL transactions serialize answer writes, manual submission, and automatic finalization.
- Results are evaluated server-side with unanswered questions worth zero; score details stay hidden from students until an authorized Examiner or Administrator publishes them. A hosted worker scans overdue attempts at startup and every five seconds.
- Protected requests validate JWT signature, issuer, audience, expiry, active account, and current role. Login and monitoring rate-limit policies, restricted CORS, Swagger Bearer support, and centralized ProblemDetails are configured.
- Local JWT signing key is random per development process if omitted; production requires a configured key of at least 32 characters.
- Data Protection keys are directed to ignored `D:\project\.local\data-protection-keys` so ASP.NET startup stays inside the workspace.
- Seven xUnit v3 tests cover four-option/single-answer MCQ rules (including invalid counts, duplicates, and correct-answer selection) and password hashing. `global.json` selects the .NET 10 Microsoft Testing Platform runner.
- The frontend remains a real API-health shell; exam workflows are pending.

## Verification evidence

- Backend build after models, migration, services, and controllers: passed with 0 warnings/errors.
- Latest backend build: passed with 0 warnings/errors.
- `dotnet test --project tests/ExamSphere.Api.Tests/ExamSphere.Api.Tests.csproj`: passed, 30/30, using xUnit v3 and Microsoft Testing Platform. Cases cover exact deadline rejection, scoring, cross-question option rejection, answer-key-free student option DTOs, and role/ownership checks.
- Latest frontend production build and lint: passed.
- `dotnet ef migrations add InitialCreate` generated and compiled the initial migration.
- Frontend build and lint from the scaffold commit: passed.
- Runtime smoke checks after workspace-scoped key configuration: `/api/health` returned 200 with `databaseConfigured=false`; unauthenticated user, exam, student exam, attempt, answer, submit, and result routes returned 401 ProblemDetails; Swagger includes the route families and its `StudentOptionResponse` schema has only `id`, `text`, and `sortOrder`. The app starts with the finalization worker idle when no DB connection is configured.
- NuGet vulnerability audits for the API and test projects reported no vulnerable packages.
- PostgreSQL login, migration application, successful DB login, CRUD data, persisted attempt deadlines, true parallel answer/submission tests, worker recovery after a process restart, PostgreSQL integration tests, and end-to-end flows are not yet verified.

## Workspace notes

- Some empty, untracked directories remain nested under `backend` from an initial path mistake. Shell policy rejected removing them; they contain no files and are not in Git.
- The first two API smoke runs showed MVC initializing ASP.NET's default Data Protection key store under the user profile outside the workspace. Those runs were stopped, and that external directory was not inspected. A subsequent smoke run showed no user-profile key-store message after keys were explicitly directed to the gitignored workspace path.
