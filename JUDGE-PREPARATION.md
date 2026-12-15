# ExamSphere Judge Preparation

This guide describes the code currently in this repository as of 2026-12-15. It is a code review and demo guide, not a claim that the unfinished database-backed workflows have passed end-to-end testing.

## Status at a glance

| Area | Current status | Evidence / limitation |
|---|---|---|
| React/Vite frontend | Implemented and production bundle builds | Login and role screens are wired to API routes. No browser-driven end-to-end test has run. |
| ASP.NET Core API | Implemented; build passes | Controllers, services, DTOs, validation, JWT authorization, rate limits and ProblemDetails are present. |
| PostgreSQL schema | Initial EF Core migration generated | Local database credentials are unavailable; migration has not been applied. CRUD, transactions, locks, constraints and restart recovery have not been exercised against a live database. |
| Automated tests | 34/34 xUnit unit tests pass | These test rules, seed definitions and config key mapping, not PostgreSQL concurrency or full HTTP flows. |
| Runtime smoke checks | Health and Swagger return 200; new protected endpoints return 401 ProblemDetails without a token | Health reports `databaseConfigured: false`; it does not prove database connectivity. |
| Postman collection | Authored: 27 ordered requests and assertions; both JSON files parse | Not executed because PostgreSQL is unavailable; its assertions are not test evidence yet. |
| Demo seed/accounts | Opt-in Development seeder is implemented | Not run: local PostgreSQL is unavailable, so there are no seeded records yet. Screenshots remain pending. |
| Optional SignalR / AI monitoring | Not implemented | Not required for the current core milestone; no face recognition or recording exists. |

## System in one picture

```mermaid
flowchart LR
  Browser[React UI] -->|JSON + Bearer JWT| Controllers[ASP.NET Core Controllers]
  Controllers --> Services[Scoped domain Services]
  Services --> EF[EF Core ApplicationDbContext]
  EF -->|Npgsql| PG[(PostgreSQL)]
  Worker[AttemptFinalizationWorker] --> Services
  Services -->|DTO / ProblemDetails JSON| Controllers
  Controllers --> Browser
```

The frontend calls the `/api` base URL from `VITE_API_BASE_URL` using `frontend/src/lib/api.js`. Controllers bind and validate DTOs, services apply role/ownership/business rules, EF Core persists the data through Npgsql, and the API serializes a response DTO or a ProblemDetails error. `AttemptFinalizationWorker` calls the same attempt service used by the HTTP API.

For the source-level component map and entity relationships, see [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) and [`docs/ER-DIAGRAM.md`](docs/ER-DIAGRAM.md).

## Milestone 1 — API foundation, relational model and contracts

### What, how and why

The project has a .NET 10 ASP.NET Core API, React 19/Vite frontend, and an EF Core/Npgsql PostgreSQL data layer. `API-CONTRACTS.md` was written before the interconnected feature endpoints so the frontend, controllers, Swagger and later Postman requests have a shared route/DTO/role/error definition. Controllers stay thin; services own application rules; `ApplicationDbContext` defines relational constraints; EF migration files provide a repeatable schema change.

The schema models `Users`, `Subjects`, `Questions`, `QuestionOptions`, `Examinations`, `ExamQuestions`, `ExamAssignments`, `ExamAttempts`, `StudentAnswers`, `ExamResults` and `ExamActivityLogs`. Foreign keys, query indexes, and unique/check constraints encode invariants at the database boundary as well as in service code. For example, the model has one attempt per exam/student, one answer per attempt/question, and one result per attempt.

### Files and responsibilities

- [`API-CONTRACTS.md`](API-CONTRACTS.md): routes, DTO shapes, role rules, errors, and timing promises.
- [`backend/Program.cs`](backend/Program.cs): dependency injection, JSON enum serialization, Swagger bearer setup, auth, rate limiting, CORS, ProblemDetails and middleware order.
- [`backend/Data/ApplicationDbContext.cs`](backend/Data/ApplicationDbContext.cs): entity sets, relationships, indexes and database constraints.
- [`backend/Migrations/20261215063249_InitialCreate.cs`](backend/Migrations/20261215063249_InitialCreate.cs): generated initial schema migration (not yet applied locally).
- [`backend/Models/`](backend/Models/): relational entities and enums.
- [`backend/Data/LocalEnvironmentConfiguration.cs`](backend/Data/LocalEnvironmentConfiguration.cs) and [`backend/.env.example`](backend/.env.example): local configuration loading/example; real secrets are ignored and must not be committed.

### Frontend / backend / database communication

At this stage, `apiRequest()` sends JSON to `http://localhost:5080/api` by default and adds `Authorization: Bearer ...` when a token exists. An API controller calls its injected service; the service uses the scoped EF Core `ApplicationDbContext`; Npgsql translates LINQ to PostgreSQL SQL. The response goes back as a DTO. This flow is implemented, but successful database calls remain unverified because no local PostgreSQL login has been configured.

### Security and validation

`Program.cs` registers centralized exception handling and maps model-binding failures to `ValidationProblemDetails`. JWT bearer validation checks signature, issuer, audience and lifetime. The initial migration has unique/check constraints to reject invalid duplicate relational states even if application-level checks are bypassed.

### Technical challenge and resolution

The local PostgreSQL service accepts connections but has no working credentials supplied to this workspace. We kept the actual app database as PostgreSQL and generated the EF migration; we did not replace it with an in-memory database or claim integration tests. Configuration can be supplied locally through ignored `backend/.env.local` or .NET environment/user secrets.

### Tests and current demo

`dotnet build backend/ExamSphere.Api.csproj --no-restore` passed with 0 warnings and 0 errors. Runtime smoke checks returned `/api/health` 200 and Swagger JSON 200. The health response currently says `databaseConfigured: false`; it checks configuration presence, not successful PostgreSQL connectivity. The migration has not been applied.

**Judge demo:** open `/swagger` to show the contract and bearer-token support, then `/api/health` to show the API process. Be explicit that the live database is not configured in this workspace. Do not demonstrate CRUD as if it persisted.

**Likely question:** “Why do you have both service validation and database constraints?”

**Short English answer:** “Services return clear domain errors; PostgreSQL constraints are the final protection against duplicate or invalid relational state.”

## Milestone 2 — Authentication, roles, account administration and question bank

### What, how and why

Login uses ASP.NET Core `PasswordHasher<User>` and returns a signed JWT with the account ID, name, email and role. Administrator APIs create/update/activate/deactivate accounts; public role registration is not provided. Administrator and Examiner APIs manage subjects and MCQs, with Examiner scope restricted to subjects they own. A question requires exactly four distinct options and exactly one correct answer.

### Files and methods

- [`backend/Services/AuthService.cs`](backend/Services/AuthService.cs), `LoginAsync`: normalizes email, verifies the password hash, rejects missing/inactive accounts, and requests a token.
- [`backend/Services/JwtTokenService.cs`](backend/Services/JwtTokenService.cs), `Create`: adds identity/role claims and signs a time-limited HMAC-SHA256 JWT.
- [`backend/Program.cs`](backend/Program.cs), `OnTokenValidated`: looks up the account on protected requests and rejects inactive accounts or changed roles.
- [`backend/Controllers/UsersController.cs`](backend/Controllers/UsersController.cs) and [`backend/Services/UserService.cs`](backend/Services/UserService.cs): Administrator-only CRUD/status management; password hashes are never returned; self-deactivation and removal of the last active Administrator are blocked.
- [`backend/Controllers/SubjectsController.cs`](backend/Controllers/SubjectsController.cs) and `SubjectService`: subject operations.
- [`backend/Controllers/QuestionsController.cs`](backend/Controllers/QuestionsController.cs), [`backend/Services/QuestionService.cs`](backend/Services/QuestionService.cs), `McqQuestionRules`: authorized question management and MCQ validation.
- [`backend/Services/ResourceAccessRules.cs`](backend/Services/ResourceAccessRules.cs): common role/owner checks.
- [`backend/DTOs/AttemptDtos.cs`](backend/DTOs/AttemptDtos.cs), `StudentOptionResponse`: a student option has only `Id`, `Text` and `SortOrder`; it has no `IsCorrect` field.
- [`frontend/src/components/LoginView.jsx`](frontend/src/components/LoginView.jsx), `UsersView.jsx`, and `ContentView.jsx`: login, Administrator account management, and staff subject/question screens.

### Frontend / backend / database communication

`LoginView` posts `{ email, password }` to `/auth/login`; the API returns `accessToken`, `expiresAtUtc`, and a safe user summary. The frontend stores the token in tab-scoped `sessionStorage`. `apiRequest()` sends it on later calls. The API authorizes the route, then services load/update users, subjects and questions through EF Core. The staff question response may include `isCorrect`; only authorized staff routes use that DTO.

### Security and validation

Protected API requests validate JWT signature, issuer, audience, lifetime, active status, and the user's current database role. The `/users` controller is Administrator-only. Examiner question access checks the question's subject owner against the authenticated user ID. Passwords are hashed, not stored in clear text. The user service prevents an Administrator from deactivating themself and prevents the last active Administrator from being removed. Server-side DTO validation complements the browser's required fields and option checks.

Student attempt DTOs use a separate safe option type, so student APIs do not serialize `IsCorrect`. A unit test checks that `StudentOptionResponse` has no property whose name contains “Correct”; that is a DTO-shape test, not a database-backed HTTP leak test.

### Technical challenge and resolution

Staff need to see the answer key while students must never receive it. We use separate staff/student response DTOs instead of returning a shared option entity and trying to hide a property in the UI. Another challenge is ownership: a valid Examiner token alone is insufficient; the service must verify that the target subject belongs to that Examiner.

### Tests and current demo

`dotnet test --project tests/ExamSphere.Api.Tests/ExamSphere.Api.Tests.csproj` passed 34/34 unit tests. These include password-hash verification, four-option/single-correct MCQ rules, role/ownership helper rules, deadline/evaluation boundaries, and answer-key DTO shape. PostgreSQL login/CRUD and a real student HTTP payload scan are pending.

**Judge demo:** with a configured database and admin account, sign in as Administrator, create an Examiner and Student, then create a subject and four-option question. Sign in as the Examiner and try the other Examiner's subject; the service should deny access. Sign in as a Student and inspect an attempt response: option objects contain only `id`, `text`, `sortOrder`.

**Likely question:** “If Examiner A has a valid token, what stops them editing Examiner B’s question?”

**Short English answer:** “`QuestionService` checks the question’s subject owner against the authenticated Examiner ID and returns 403 when they do not match.”

## Milestone 3 — Exam setup, scheduling, assignments and publication

### What, how and why

Administrators and Examiners create a draft exam from active questions in one subject. The server computes total marks from those questions; it does not trust a client-supplied total. Staff assign active Student accounts and publish only after exam validation. First publication and attempt creation lock exam content and assignment changes. PostgreSQL transactions and row locks serialize publication/start and question/exam changes.

### Files and methods

- [`backend/Controllers/ExamsController.cs`](backend/Controllers/ExamsController.cs): list, create, update, publish/unpublish and assignment endpoints.
- [`backend/Services/ExamService.cs`](backend/Services/ExamService.cs), `CreateAsync`, `UpdateAsync`, `PublishAsync`, `UnpublishAsync`, `SetAssignmentsAsync`: exam validation and state transitions.
- [`backend/Services/ExamRules.cs`](backend/Services/ExamRules.cs), `EnsureEligibleToStart`: shared schedule/publication/assignment boundaries.
- [`backend/Data/PostgresRowLock.cs`](backend/Data/PostgresRowLock.cs), `LockExaminationAsync` and `LockQuestionAsync`: PostgreSQL `SELECT ... FOR UPDATE` helpers.
- [`backend/Models/Examination.cs`](backend/Models/Examination.cs), `ExamQuestion.cs`, and `ExamAssignment.cs`: scheduled exam, ordered question membership and active assignment records.
- [`frontend/src/components/ExamsView.jsx`](frontend/src/components/ExamsView.jsx): draft builder, assignment editor, publish controls and monitoring review entry point.

### Frontend / backend / database communication

The frontend loads `/subjects`, `/questions` and `/exams`; creates an exam with question IDs and UTC schedule; and sends `PUT /exams/{id}/assignments` with student IDs. The API checks that all questions belong to the chosen subject and calculates total marks. The frontend then calls `/publish`. EF Core persists the exam, its ordered question links and assignments in PostgreSQL.

### Security and validation

Controller role attributes restrict management to Administrator/Examiner. The service enforces subject ownership, active subject/question status, unique positive question IDs, schedule ordering and passing marks bounds. Assignment replacement rejects duplicate IDs and requires every target to be an active Student. Exam and question row locks protect the state transition. Once `PublishedAtUtc` has been set or attempts exist, the API refuses changes to question content, exam configuration and assignments. Unpublishing does not unlock previously published material.

### Technical challenge and resolution

The total score could be manipulated if taken from the browser. The API calculates it from authoritative question marks. A second issue is a race where a question or exam changes while another request publishes or starts it. The service transaction locks the relevant PostgreSQL rows and then rechecks the rules. These guarantees are implemented in code, but need live PostgreSQL contention tests before claiming database verification.

### Tests and current demo

Unit tests cover exam start eligibility boundaries (unpublished, unassigned, before start and at end) and deadline calculation. API smoke checks confirm the exam routes are in Swagger and anonymous protected calls receive 401. Database-backed draft/publish/assignment flow has not run.

**Judge demo:** create a subject and questions, create a draft with a future start/end, assign a Student ID, publish, then log in as that assigned Student. Attempt to assign a non-Student or publish an exam with no active assignments to show server rejection. Requires a migrated/configured database.

**Likely question:** “Why calculate total marks in the backend?”

**Short English answer:** “The API loads the selected active questions and sums their stored marks, so the client cannot choose its own exam total.”

## Milestone 4 — Timed attempts, saving answers, finalization and results

### What, how and why

An assigned Student starts or resumes one persisted attempt. The API captures server time with injectable `TimeProvider`, persists `StartedAtUtc` and `DeadlineAtUtc`, and returns safe question/options DTOs. Each answer write is validated and saved in a transaction. Manual submission and background automatic finalization call the same scoring path. Results are stored once per attempt and remain hidden from Students until staff publish them.

### Files and methods

- [`backend/Services/ExamAttemptService.cs`](backend/Services/ExamAttemptService.cs): `StartAsync`, `StartWithinTransactionAsync`, `GetByIdAsync`, `SaveAnswerAsync`, `SubmitAsync`, `FinalizeOverdueAttemptsAsync`, `FinalizeIfStillOverdueAsync`, and `FinalizeLockedAttempt`.
- [`backend/Services/ExamRules.cs`](backend/Services/ExamRules.cs): `CalculateDeadline`, `IsBeforeDeadline`, `EnsureEligibleToStart`.
- [`backend/Services/ExamEvaluationRules.cs`](backend/Services/ExamEvaluationRules.cs): validates option/question relation and calculates MCQ score, percentage, pass/fail and zero-mark unanswered count.
- [`backend/Data/PostgresRowLock.cs`](backend/Data/PostgresRowLock.cs), `LockAttemptAsync` and `LockAttemptForStudentAsync`: serialize writers and concurrent start requests.
- [`backend/BackgroundServices/AttemptFinalizationWorker.cs`](backend/BackgroundServices/AttemptFinalizationWorker.cs): immediate overdue scan at startup, then repeated five-second scans.
- [`backend/Services/ResultService.cs`](backend/Services/ResultService.cs) and [`backend/Controllers/ResultsController.cs`](backend/Controllers/ResultsController.cs): role-scoped reads and staff publication.
- [`frontend/src/components/StudentExamsView.jsx`](frontend/src/components/StudentExamsView.jsx) and [`ExamAttemptView.jsx`](frontend/src/components/ExamAttemptView.jsx): start/resume, timer, answer-save status, confirmation and submission receipt.
- [`frontend/src/components/ResultsView.jsx`](frontend/src/components/ResultsView.jsx): staff review/publication and student published-result display.

### Deadline and transaction explanation

`ExamRules.CalculateDeadline(start, scheduledEnd, duration)` uses `scheduledEnd` when there is no individual duration. With a duration, it returns the earlier of `start + duration` and `scheduledEnd`. The deadline is stored on the attempt; the client countdown is only a display. The server checks the persisted deadline for every answer write and submission.

The answer path takes a row lock on the attempt, checks the student owns it, rejects a late/finalized attempt, checks the question belongs to the exam, and checks the selected option belongs to that exact question. If the request arrives at/after the deadline, it finalizes and commits the attempt, then returns HTTP 409. This makes the boundary independent of whether the background worker has run yet.

### Security and validation

Only assigned Students can start. A Student can read/update only their own attempt. Staff reads are limited by Administrator/owning Examiner access checks. Option IDs are validated against the selected attempt question, not just against any option in the database. The student attempt response type exposes no correctness flag. Results for Students are filtered to their own published results; staff can read their authorized scope and publish results. The database defines unique indexes for one exam/student attempt, one answer/question per attempt and one result/attempt.

### Technical challenges and resolution

Answer-save, manual-submit and timer-worker requests can arrive at the same time. The service wraps them in a transaction and locks the same attempt row so one operation observes the state committed by the previous one. Unique constraints provide a final duplicate-prevention layer. A unique violation during simultaneous start is caught and the existing attempt is reloaded. Persisting the deadline means refresh/reconnect does not restart the timer.

The test/build commands initially overlapped and the test compiler could not write the API DLL while the build was using it. I reran them sequentially; the isolated test run passed. No claim of real PostgreSQL concurrency testing is made.

### Tests and current demo

34/34 xUnit tests pass. Current cases cover scheduled-end/default deadline, shorter/capped duration, non-positive duration, exact/after-deadline rejection, start eligibility, correct/incorrect/unanswered scoring, pass threshold, cross-question option rejection, safe student option DTO shape, valid ten-question seed definitions, and configuration key mapping. The real worker restart path, transaction contention, and persistence are pending PostgreSQL.

**Judge demo:** as an assigned Student, start an exam, answer a question, refresh and resume to show persisted state, submit, then sign in as staff and publish the result. For the deadline path, set a short duration and show that an answer request at the deadline receives 409 after automatic finalization. These live demonstrations require PostgreSQL and seeded accounts, neither is configured yet.

**Likely question:** “What happens if an answer request lands exactly at the deadline?”

**Short English answer:** “The server rejects the answer, finalizes the attempt automatically, commits the result, and returns 409 Conflict.”

## Milestone 5 — Monitoring, dashboards and connected role-based frontend

### What, how and why

The current source adds activity logging for tab hidden, window blur, fullscreen exit, copy, paste and context-menu events. A student-facing in-app notice is shown and the event is sent to the API; staff can review activity per exam. Events are review signals and do not produce automatic penalties. Three role-scoped dashboards query actual database counts. The React shell now connects login, role navigation, administration, question bank, exams, student attempts, dashboards, activity review and results.

### Files and methods

- [`backend/Controllers/MonitoringController.cs`](backend/Controllers/MonitoringController.cs), `Record` and `GetForExam`.
- [`backend/Services/MonitoringService.cs`](backend/Services/MonitoringService.cs), `RecordAsync` and `GetForExamAsync`.
- [`backend/Controllers/DashboardsController.cs`](backend/Controllers/DashboardsController.cs) and [`backend/Services/DashboardService.cs`](backend/Services/DashboardService.cs), role-specific dashboard counts.
- [`backend/DTOs/MonitoringDtos.cs`](backend/DTOs/MonitoringDtos.cs) and [`DashboardDtos.cs`](backend/DTOs/DashboardDtos.cs): API response/request shapes.
- [`frontend/src/hooks/useExamMonitoring.js`](frontend/src/hooks/useExamMonitoring.js): browser event listeners and activity POST requests.
- [`frontend/src/components/ExamAttemptView.jsx`](frontend/src/components/ExamAttemptView.jsx): server-anchored display countdown, answer save UI, event notice and submit confirmation.
- [`frontend/src/components/DashboardView.jsx`](frontend/src/components/DashboardView.jsx): dashboard endpoint by role.
- [`frontend/src/components/ExamsView.jsx`](frontend/src/components/ExamsView.jsx): staff activity table.
- [`frontend/src/components/ResultsView.jsx`](frontend/src/components/ResultsView.jsx): result publication/view.
- [`frontend/src/App.jsx`](frontend/src/App.jsx), [`frontend/src/lib/api.js`](frontend/src/lib/api.js), [`frontend/src/index.css`](frontend/src/index.css): login/session shell, common API client, base form/table styles.

### Frontend / backend / database communication

`App.jsx` reads the current tab-scoped session and selects navigation from the authenticated role. `apiRequest()` adds the bearer token and turns API `ProblemDetails.detail` into a user-facing message. Dashboard views call `/dashboards/admin`, `/dashboards/examiner` or `/dashboards/student`; the API service counts records from EF/PostgreSQL in the caller's permitted scope. During an attempt, the monitoring hook posts an event to `/attempts/{attemptId}/activity`; the API uses its own `TimeProvider` receipt timestamp, verifies the active attempt belongs to the authenticated Student, then inserts an `ExamActivityLog`. Staff fetch `/exams/{examId}/activity`.

### Security and validation

The monitoring write endpoint is Student-only, rate-limited to 60 events/minute per user/attempt, checks attempt ownership/status and rejects at/after deadline. Staff activity reads require Administrator or the Examiner who owns the exam. The API ignores client timestamps and records server time. Dashboards have explicit role attributes and database filters. CORS only allows configured origins (default local Vite origin). Events are disclosed in the attempt UI; the UI does not claim they prove misconduct or enforce penalties.

### Technical challenge and resolution

Browser signals are client-generated and can be blocked or spoofed, so they are treated as best-effort human-review evidence, not authoritative proof. Server receipt timestamps, ownership checks and rate limits protect the log endpoint from a client inventing another student's attempt/time. The frontend countdown estimates from the server time returned with the attempt and a local clock anchor, but the backend persisted deadline remains authoritative.

### Tests and current demo

`npm run build` passed with Vite 8.4.3; `npm run lint` passed with no warnings. Runtime smoke checks returned 200 for health and Swagger; anonymous requests to `/api/dashboards/admin` and `POST /api/attempts/1/activity` returned 401 with `application/problem+json`. Swagger contains the new dashboard and monitoring routes. Backend build passed and the current 34 xUnit tests passed. PostgreSQL-backed dashboard data and activity inserts are not verified.

**Judge demo:** after database setup, sign in by role and show that each dashboard exposes its own counts. As a Student, open an attempt and switch tabs or use copy/context menu; show the visible notice. As authorized staff, open the exam Activity view. Explain that it is review-only. Publish a result and show that it then appears to the Student.

**Likely question:** “Can monitoring events automatically fail or punish a student?”

**Short English answer:** “No. We log disclosed browser signals for human review; there is no automatic penalty logic.”

## Milestone 6 — Postman workflow artifact (authored, execution pending)

### What, how and why

The repository now has an importable Postman collection with 27 ordered requests covering health, Administrator/Examiner/Student authentication, user creation, subject/question creation, exam creation/assignment/publication, attempt start, answer-key confidentiality, invalid cross-question option rejection, answer saving, activity, submission, result review/publication, and role/anonymous denial. The environment keeps credentials and generated tokens as local values. Pre-request scripts generate unique Examiner/Student accounts and exam dates, so each run can use a disposable database without hard-coded real accounts.

### Files, communication and security

- [`postman/ExamSphere.postman_collection.json`](postman/ExamSphere.postman_collection.json): request order and `pm.test` response assertions.
- [`postman/ExamSphere.postman_environment.json`](postman/ExamSphere.postman_environment.json): local environment defaults; admin credential values are blank.
- [`postman/README.md`](postman/README.md): import/setup instructions and warning about exporting populated secrets.

Requests send the same JSON DTOs and bearer tokens used by the React frontend and documented in `API-CONTRACTS.md`. Postman test scripts save tokens/IDs in the selected local environment. The generated Examiner and Student passwords remain in that local environment; do not commit an environment after it has been populated.

### Technical challenge, test evidence and live use

Postman has no useful happy-path response without a migrated database and Administrator login. We authored the request chain and parsed both JSON files, but have **not** run the collection or verified those assertions against the API. Do not call them passing tests. Import both files, select **ExamSphere local**, enter a local Administrator login, and run against a disposable PostgreSQL database after the migration is applied.

**Likely question:** “Have these Postman tests passed?”

**Short English answer:** “The 27-request collection is authored and JSON-validated, but it has not run; PostgreSQL credentials and an initialized database are still required.”

## Milestone 7 — Safe opt-in Development demo seeding

### What, how and why

An opt-in Development seeder now creates missing demo Administrator, Examiner and Student accounts, an Examiner-owned Mathematics subject, ten valid four-option MCQs, and one published 30-minute exam assigned to the demo Student. `Seed:Enabled` defaults to false. Each account gets the password configured in local secret settings, hashed with the existing ASP.NET Core `PasswordHasher<User>`. The seeder checks existing role/status rather than resetting passwords or reactivating accounts. It is idempotent for the stable users, subject, questions and current-UTC-day exam.

After it creates the exam draft and assignment in one transaction, it calls the normal `IExamService.PublishAsync` path so publication rules still run. The database migration must already be applied. The seeder is invoked during application startup only when enabled, and startup rejects the flag outside Development.

### Files, methods and frontend/backend/database flow

- [`backend/Program.cs`](backend/Program.cs): registers `DemoDataSeeder` and invokes it only when `Seed:Enabled` is true in Development.
- [`backend/Data/DemoDataSeeder.cs`](backend/Data/DemoDataSeeder.cs), `SeedAsync`, `GetOrCreateUserAsync`, `ReadEmail`: validates local settings, opens an EF transaction, gets/creates records and publishes through `IExamService`.
- [`backend/Services/DemoSeedData.cs`](backend/Services/DemoSeedData.cs): ten deterministic question/option definitions.
- [`backend/Data/LocalEnvironmentConfiguration.cs`](backend/Data/LocalEnvironmentConfiguration.cs), `NormalizeKey`: maps dotenv keys like `ConnectionStrings__DefaultConnection` to `.NET` configuration paths like `ConnectionStrings:DefaultConnection`.
- [`backend/Data/ApplicationDbContextFactory.cs`](backend/Data/ApplicationDbContextFactory.cs): reads the normalized local connection string for EF tooling.
- [`backend/.env.example`](backend/.env.example) and [`docs/HOW-TO-RUN.md`](docs/HOW-TO-RUN.md): placeholders and local setup steps; the actual `.env.local` remains ignored.
- [`tests/ExamSphere.Api.Tests/DemoSeedDataTests.cs`](tests/ExamSphere.Api.Tests/DemoSeedDataTests.cs) and `LocalEnvironmentConfigurationTests.cs`: definition/key-mapping unit tests.

On startup, `Program` resolves the scoped seeder; the seeder uses EF Core/Npgsql to write user, subject, question, exam and assignment rows in PostgreSQL. It then delegates publication to the existing exam service. The React app and Postman collection use those seeded accounts through the regular login endpoint; the seeder itself does not bypass HTTP authorization for later operations.

### Actual code snippet, line by line

From `backend/Program.cs`:

```csharp
if (builder.Configuration.GetValue<bool>("Seed:Enabled"))
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Seed:Enabled can only be used in the Development environment.");
    }

    await using var seedScope = app.Services.CreateAsyncScope();
    await seedScope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync();
}
```

- `Seed:Enabled` false/missing ho toh seeder skip hota hai.
- Flag true ho toh next check environment verify karta hai; Production mein startup fail hota hai.
- `CreateAsyncScope()` scoped `ApplicationDbContext` ke liye sahi lifetime banata hai.
- `GetRequiredService` DI se registered `DemoDataSeeder` leta hai; `SeedAsync()` actual seed workflow chalata hai.

From `backend/Data/LocalEnvironmentConfiguration.cs`:

```csharp
public static string NormalizeKey(string key) => key.Replace("__", ConfigurationPath.KeyDelimiter, StringComparison.Ordinal);
```

Hinglish: `.env.local` mein `Seed__Enabled` ya `ConnectionStrings__DefaultConnection` likha hota hai. Yeh line `__` ko .NET ke `:` delimiter mein badalti hai, jisse configuration lookup `Seed:Enabled` aur `ConnectionStrings:DefaultConnection` ko sahi value deta hai.

### Security and validation

Seeding is disabled unless an explicit local flag is set and is rejected outside Development. It requires three distinct valid emails and a local password with at least 12 characters. Passwords and JWTs are never logged. Existing accounts must already be active and have the expected role; their password and role are not changed. A disabled subject, archived/invalid seeded question, or missing assignment on an existing published demo exam causes a clear setup failure instead of silently rewriting exam data.

### Technical challenge and test evidence

The existing `.env.local` parser initially preserved double underscores, which would not be interpreted as nested keys by the in-memory configuration provider. `NormalizeKey` now converts `__` to `:`; the design-time EF factory uses the normalized connection-string key too. The backend build passes with 0 warnings/errors and the test suite passes 34/34, including tests for ten valid four-option seed questions and configuration key mapping.

The seeder has **not** run against PostgreSQL because this workspace still has no working local DB credentials and no applied migration. Therefore no demo account, subject, question or exam record has been created in a live database yet.

### Live demo steps and judge question

After a local database is available: copy `backend/.env.example` to ignored `backend/.env.local`; enter distinct demo emails and a strong password; set `Seed__Enabled=true`; apply the EF migration; start the API in Development; then log in with each configured email and the local demo password. Confirm the logs say only that demo data is ready, not print credentials. Disable seeding after initial setup.

**Likely question:** “Are the demo users/passwords hard-coded, and has this seed been run?”

**Short English answer:** “No credentials are hard-coded. An opt-in Development seeder reads local settings and hashes the password; its unit-tested source is ready, but it has not run because PostgreSQL is not configured.”

## Milestone 8 — README, architecture and ER documentation

### What changed and why

The top-level README now reflects the actual implementation and evidence rather than the old scaffold-only state. It links setup, API contracts, architecture, ER diagram, judge preparation, Postman and current limitations. `docs/ARCHITECTURE.md` records the controller/service/EF/Npgsql/background-worker request path and security boundaries. `docs/ER-DIAGRAM.md` diagrams the current EF entities and lists uniqueness/check constraints. These docs let judges trace the code and database model without claiming the migration or workflows were exercised.

### Files, demo and verification

- [`README.md`](README.md): feature status, stack, setup, build/test commands, and honest database/verification status.
- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md): data flow, layers, auth, timing/concurrency and current limitations.
- [`docs/API-DOCUMENTATION.md`](docs/API-DOCUMENTATION.md): implemented route reference, roles, examples and verification boundary.
- [`docs/POSTGRESQL-LOCAL-SETUP.md`](docs/POSTGRESQL-LOCAL-SETUP.md): password-safe local role/database creation and migration/seed steps.
- [`docs/ER-DIAGRAM.md`](docs/ER-DIAGRAM.md): entity relationships and model constraints.
- [`docs/HOW-TO-RUN.md`](docs/HOW-TO-RUN.md): local DB, migration and opt-in demo seed instructions.

This is a documentation milestone; it does not change API/database behavior. A live demo still needs the local migration/seed setup. Use the README/architecture diagram to explain layers and the ER diagram to show how an attempt and result relate. The actual backend/frontend/unit test evidence remains 0-warning build, 34/34 xUnit, frontend build/lint; PostgreSQL behavior is still unverified.

## Milestone 9 — Browser login-page render before database setup

Microsoft Edge loaded the running Vite frontend and rendered the login page at 1440x1000. The capture is in [`screenshots/login-pre-database.png`](screenshots/login-pre-database.png) and linked from the README. An interactive browser check confirmed the Email and Password fields are required: empty submit focuses Email; a sample-format address with no password focuses Password. The sample was cleared, the console showed no errors, and no login request or credentials were submitted. This does not verify authentication, API communication, roles, or database workflows.

**Likely question:** “Where can I see how a saved answer connects to its result?”

**Short English answer:** “`ER-DIAGRAM.md` shows StudentAnswer linked to its attempt, question and selected option; the attempt can have one result, enforced by a unique index.”

## Important snippets from the actual code

### 1. Active account and role are rechecked for every protected request

From `backend/Program.cs`:

```csharp
var isActive = await db.Users.AsNoTracking()
    .AnyAsync(user => user.Id == userId && user.IsActive && user.Role == role,
        context.HttpContext.RequestAborted);
if (!isActive) context.Fail("Account is inactive or its role has changed.");
```

- `AsNoTracking()` is a read-only lookup; EF does not need to track this account entity.
- `user.Id == userId` ties the JWT subject to a real account.
- `user.IsActive` blocks deactivated accounts even if the token has not expired.
- `user.Role == role` blocks a stale token after an Administrator changes that account's role.
- `context.Fail(...)` makes bearer authentication fail, so the controller does not run.

### 2. Examiner must own the subject used for a question

From `backend/Services/QuestionService.cs`:

```csharp
var subject = await GetManageableSubjectAsync(request.SubjectId, role, userId, cancellationToken);
if (!subject.IsActive) throw DomainException.Conflict("Questions cannot be added to an inactive subject.");
```

`GetManageableSubjectAsync` loads the requested subject and calls `EnsureSubjectOwner`. That calls `ResourceAccessRules.EnsureManagerCanAccessOwnedResource(role, subject.OwnerUserId, userId)`. Hinglish: “Token valid hai, but resource ka owner bhi match hona chahiye; Examiner doosre examiner ke subject par question add nahi kar sakta.”

### 3. Server calculates and caps an attempt deadline

From `backend/Services/ExamRules.cs`:

```csharp
if (durationMinutes is null) return scheduledEndsAtUtc;
if (durationMinutes <= 0)
{
    throw DomainException.BadRequest("Examination duration must be greater than zero minutes.");
}
DateTime individualDeadline;
try
{
    individualDeadline = startedAtUtc.AddMinutes(durationMinutes.Value);
}
catch (ArgumentOutOfRangeException)
{
    throw DomainException.BadRequest("Examination duration is outside the supported range.");
}
return individualDeadline < scheduledEndsAtUtc ? individualDeadline : scheduledEndsAtUtc;
```

- Duration absent: scheduled exam end is the deadline.
- Duration zero/negative: reject invalid configuration.
- Otherwise calculate `attempt start + configured minutes`.
- Choose the earlier deadline so an individual timer cannot extend past the scheduled exam window.

Example: exam ends at 12:00; start is 10:15; duration is 45 minutes. Deadline is 11:00. Without duration, it is 12:00.

### 4. Late answer is rejected after automatic finalization

From `backend/Services/ExamAttemptService.cs`, `SaveAnswerAsync`:

```csharp
var now = timeProvider.GetUtcNow().UtcDateTime;
if (attempt.Status == AttemptStatus.Active && !ExamRules.IsBeforeDeadline(now, attempt.DeadlineAtUtc))
{
    FinalizeLockedAttempt(attempt, SubmissionMode.Automatic, now);
    await db.SaveChangesAsync(cancellationToken);
    await transaction.CommitAsync(cancellationToken);
    throw DomainException.Conflict("The answer arrived at or after the examination deadline.");
}
```

- `TimeProvider` gives the server time; the browser does not decide whether it is late.
- The condition is false only when `now < deadline`, so equality is late.
- The service creates the final result and saves it before committing.
- Only after the commit does it return `409 Conflict`; the submitted late answer is never written.
- The surrounding method has already locked the attempt row inside a database transaction.

### 5. Student options are a separate, answer-key-safe DTO

From `backend/DTOs/AttemptDtos.cs`:

```csharp
public sealed record StudentOptionResponse(int Id, string Text, int SortOrder);
```

The DTO has no `IsCorrect` property or correct-option ID. `ExamAttemptService.ToAttemptResponse` maps options into this type. Hinglish: “Entity mein answer key stored hai, lekin Student ko entity serialize nahi karte; safe DTO banake sirf option ID, text aur order bhejte hain.”

### 6. PostgreSQL constraints prevent duplicate results

From `backend/Data/ApplicationDbContext.cs`:

```csharp
modelBuilder.Entity<ExamResult>(entity =>
{
    entity.Property(x => x.TotalMarks).HasPrecision(8, 2);
    entity.Property(x => x.ObtainedMarks).HasPrecision(8, 2);
    entity.Property(x => x.Percentage).HasPrecision(6, 2);
    entity.HasIndex(x => x.ExamAttemptId).IsUnique();
});
```

EF will generate a unique index on `ExamAttemptId`; the attempt service also checks for an existing result and finalizes inside a transaction. Hinglish: “Service idempotency handle karti hai; unique DB index last line of defense hai.” This constraint exists in the migration but has not yet been applied to a local PostgreSQL database.

### 7. Frontend sends the token and handles ProblemDetails

From `frontend/src/lib/api.js`:

```javascript
if (token) headers.set('Authorization', `Bearer ${token}`)
if (body !== undefined) headers.set('Content-Type', 'application/json')
let response
try {
  response = await fetch(`${apiBase}${path}`, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
    signal,
  })
} catch (error) {
  if (error.name === 'AbortError') throw error
  throw new Error(`Cannot reach the ExamSphere API at ${apiBase}.`)
}
const payload = response.status === 204 ? null : await response.json().catch(() => null)
if (!response.ok) throw new Error(payload?.detail || payload?.title || `Request failed (${response.status}).`)
```

- Token mila hai toh standard Bearer header attach hota hai.
- JSON body ho tabhi JSON content type/body bhejte hain.
- `204` response mein body nahi hoti, isliye parse skip hota hai.
- Error response mein API ka safe `detail` ya `title` UI ko milta hai.

## Judge questions: short answer practice

1. **Why not trust the countdown shown in React?** — “React only displays the timer; the API checks the persisted deadline using server time on every write and submission.”
2. **How do you prevent a second result?** — “Finalization is transactional and idempotent, and PostgreSQL has a unique result-per-attempt index.”
3. **What is returned for an unanswered question?** — “It receives zero marks and increments the unanswered count.”
4. **Can an Examiner read another Examiner’s result or activity log?** — “No. The service filters both by the examination’s subject owner.”
5. **Does `health: ok` mean PostgreSQL is working?** — “No. The current health endpoint reports whether a connection string is configured; database connectivity still needs a live query.”
6. **Which tests prove database row-lock behavior?** — “None yet. The unit suite passes, but PostgreSQL integration/concurrency tests are pending because credentials are not configured.”
7. **What if the finalization worker was down at the deadline?** — “Late answer/read/submit paths also finalize on demand, and the worker scans overdue attempts at startup; the actual restart scenario still needs PostgreSQL verification.”

## Current demo prerequisites and honest live walkthrough

The source currently has no configured local database, no applied migration, and no seeded records. Before promising a complete live workflow, configure PostgreSQL locally without committing credentials, apply the migration, enable the Development-only seeder with local values, then run the browser/API flow and record the real result in `PROGRESS.md`.

Once those prerequisites are met, a good walkthrough is:

1. Sign in as Administrator; create an Examiner and Student.
2. Sign in as the Examiner; create a subject, four-option MCQ and a scheduled exam; assign the Student and publish.
3. Sign in as the Student; start the exam, save an answer, refresh and resume; show the deadline and answer-key-free options.
4. Trigger one browser activity event and show the visible notice; explain that it is review-only.
5. Submit, return to staff, publish the result, and show that the Student can then read it.
6. Use Swagger or Postman for an anonymous/unauthorized call and show the 401/403 ProblemDetails response.

## Pending work and statements to avoid

- Do not say PostgreSQL migration, CRUD, locking, concurrency, or worker restart recovery has been integration-tested.
- Do not say Postman tests, live demo seed/account creation, or browser end-to-end tests are complete yet. The seeder source is implemented, but has not run against PostgreSQL.
- Do not say optional SignalR or AI monitoring exists; it does not.
- Do not describe browser monitoring as tamper-proof or proof of cheating.
- GitHub confirms `ricrbhopal` has write access. The exact official PDF release time is still needed to compare against repository creation time; see `PROGRESS.md`.

## Your understanding check

Explain this to a judge in your own words: **Why does `SaveAnswerAsync` commit automatic finalization before throwing 409, and what would go wrong if it threw before the commit?**
