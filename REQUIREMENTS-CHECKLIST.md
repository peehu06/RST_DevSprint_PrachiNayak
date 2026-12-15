# ExamSphere Requirements Checklist

Status rule: do not mark a requirement verified until its code exists and supporting build/test evidence is recorded. Page numbers refer to `RST_DevSprint_Problem_Statement.pdf`; prompt-specific items are labeled separately.

## Implementation, evidence and status tracking

| Requirement | PDF reference | Code location (current/planned) | Test/verification evidence | Status |
|---|---|---|---|---|
| Original working React frontend and ASP.NET backend | pp. 2, 6 | frontend/src/App.jsx, frontend/src/components/, frontend/index.html, backend/ | Earlier backend build/34-test/lint runs passed; frontend production build passed again after the favicon fix; health returned 200 with databaseConfigured=true; Newman passed 27/27 requests and 55/55 assertions; Edge exercised all three role screens and the exam/result workflow. | API/database workflow and main browser flow verified; reliability checks pending |
| Authentication, three roles, user admin, backend authorization | p. 3 | backend/Controllers/AuthController.cs, UsersController.cs, backend/Services/AuthService.cs, UserService.cs, backend/Program.cs | All three seed accounts logged in and `/api/auth/me` returned each matching role. Edge verified Administrator user view and role navigation. Newman passed role denial (403), anonymous denial (401) and user creation; update/activation lifecycle and token edge cases remain partial. | Three-role auth and core role boundaries verified; lifecycle/security matrix partial |
| Subjects and four-option MCQs, correct-answer confidentiality | p. 4 | backend/Controllers/SubjectsController.cs, QuestionsController.cs, backend/Services/SubjectService.cs, QuestionService.cs, backend/DTOs/ | Newman created a subject and two MCQs; asserted four options and one correct option, student answer-key confidentiality, and 400 ProblemDetails for a cross-question option. Full CRUD/search remains partial. | Create, validation and confidentiality workflow verified |
| Exam configuration, scheduling, assignment, publication, server timing | p. 4 | backend/Controllers/ExamsController.cs, backend/Services/ExamService.cs, backend/Services/ExamRules.cs | Newman and Edge created/assigned/published exams. The six-request collection verified a future exam returns 409 before its start. A one-minute exam was finalized by the running worker as `Automatic`; deadline boundary unit tests passed earlier. Startup recovery/concurrency remain pending. | Main workflow, start-window boundary and live auto-finalization verified; recovery/concurrency pending |
| Student attempt UI, persisted answers, resume, submission | p. 5 | frontend/src/components/StudentExamsView.jsx, ExamAttemptView.jsx, backend/Controllers/ExamAttemptsController.cs, StudentExamsController.cs, backend/Services/ExamAttemptService.cs | Newman verified start/read/save/activity/submit and safe DTOs. Edge started an assigned exam, resumed its persisted active attempt in a later browser run, showed saved selections, added an answer through the UI and submitted. | Main browser/API attempt workflow verified; worker/concurrency checks pending |
| Evaluation, unique result, result access/publication | p. 5 | backend/Services/ExamEvaluationRules.cs, ExamAttemptService.cs, ResultService.cs, backend/Controllers/ResultsController.cs | Newman verified zero marks for an unanswered question, Examiner publication and Student visibility. The edge collection resubmitted a finalized attempt and verified exactly one result; a fresh Edge Student session rendered all three API-returned published results with zero page errors. Concurrent duplicate-finalization races remain pending. | Scoring, sequential duplicate safety and UI publication visibility verified; concurrency pending |
| Browser activity capture and authorized monitoring | pp. 5–6 | frontend/src/hooks/useExamMonitoring.js, ExamAttemptView.jsx, ExamsView.jsx, backend/Controllers/MonitoringController.cs, backend/Services/MonitoringService.cs | Newman recorded an event with server receipt time and verified owning Examiner review. Edge showed the disclosed review-only notice in the attempt UI; browser-generated event persistence still needs a dedicated check. | API monitoring verified; browser event capture partial |
| Database-backed role dashboards | p. 6 | backend/Controllers/DashboardsController.cs, backend/Services/DashboardService.cs, frontend/src/components/DashboardView.jsx | Newman read Examiner and Student dashboards. Edge loaded Administrator, Examiner and Student dashboards showing database counts and PostgreSQL configured status. | All three dashboard paths verified |
| Controllers/services/data separation, DTOs, DI, async, errors, migrations | p. 6 | backend/Controllers/, Services/, Data/, Middleware/, Migrations/ | Backend build passed in the earlier milestone; InitialCreate is now applied to PostgreSQL; Newman confirmed ProblemDetails for invalid cross-question answer and role denial. | Source, migration and API flow verified |
| Swagger/OpenAPI and Postman endpoint collection/scenarios | pp. 6–7 | backend/Program.cs, API-CONTRACTS.md, postman/ExamSphere.postman_collection.json, postman/ExamSphere.postman_environment.json | Swagger JSON previously returned 200; the primary Newman run passed 27 requests and 55 assertions. The separate six-request collection passed 10 assertions for repeat submit, one result per attempt and pre-window rejection. Its duplicate `event` key was fixed so the date pre-request executes. | Both Postman collections verified |
| Focused xUnit tests and PostgreSQL integration tests | additional requirements | tests/ExamSphere.Api.Tests/, backend/Services/, backend/Data/ | Previous xUnit v3 run passed 34/34; Newman exercised real PostgreSQL workflow. The separate backend specialist owns integration/concurrency/security suite; results are pending. | Unit and API workflow evidence recorded; specialist suite pending |
| Suggested relational schema and constraints | p. 7 | backend/Models/, Data/ApplicationDbContext.cs, Migrations/20261215063249_InitialCreate.cs, backend/Data/DemoDataSeeder.cs | Created examsphere_db owned by examsphere_app and applied InitialCreate. Development seeder logged 3 accounts, 1 subject, 10 questions and 1 exam. Postman created and persisted a full attempt/result workflow. | PostgreSQL migration, seed and workflow verified |
| Repository created within 24h; public individual repo; 5+ meaningful commits; organizer invite | pp. 8–9 | GitHub repository and commit history | Public repo `peehu06/RST_DevSprint_PrachiNayak` and six substantive implementation commits are pushed. GitHub API reports `created_at=2026-12-15T05:41:33Z`; `ricrbhopal` permission endpoint reports `write`. Exact official release timestamp is unavailable, so the 24-hour comparison remains unresolved. | Public repo, commit count and collaborator verified; release-window evidence pending |
| README contents and screenshots | pp. 9–10 | README.md, screenshots/ | Edge captured Administrator, Examiner and Student dashboards, question bank, exam attempt/answer save/resume, submission and published-result screens. README links the current captures and records the tested workflow. | Browser screenshots and README evidence present |
| Required docs and environment examples | p. 11 | API-CONTRACTS.md, THIRD_PARTY_NOTICES.md, JUDGE-PREPARATION.md, docs/API-DOCUMENTATION.md, docs/ARCHITECTURE.md, docs/ER-DIAGRAM.md, docs/HOW-TO-RUN.md, docs/POSTGRESQL-LOCAL-SETUP.md, .env.example files | Setup, architecture, ER, judge guide and API endpoint/role documentation are present. API docs record the actual migration, seed, Newman, worker and browser-result outcomes; 113 local Markdown links resolve and all Postman JSON parses. | Required documentation reviewed and examples validated |
| Deliverables and no exposed secrets | p. 12 | Root and subfolder docs/config | A high-confidence scan checked 141 tracked/non-ignored files and 323 reachable Git objects with no credential pattern; `.env.local` is ignored and absent from Git history. Newman environment password/token values are empty. | Secret/config checks passed |
| Server enforcement, recovery, reliable small implementation | p. 13 | backend/BackgroundServices/AttemptFinalizationWorker.cs, backend/Services/ExamAttemptService.cs | The live one-minute exam was finalized by the existing worker; Newman verified manual submission, repeat submission and one result per attempt. Late-write behavior under worker delay, concurrent races and restart recovery were not exercised. | Manual/worker finalization verified; reliability races/restart pending |
| Success workflow and explainable code | p. 14 | JUDGE-PREPARATION.md, application code and demo docs | Newman passed the full 27-request PostgreSQL workflow. Edge completed seeded Student attempt, answer save, submission, Examiner publication and Student visibility. Browser event capture, worker recovery and concurrency remain pending. | Main end-to-end workflow verified; reliability and monitoring follow-up pending |

## Detailed acceptance checklist

### Project rules and architecture

- [x] Original, working frontend and backend completed within the documented 10:00 AM–6:00 PM IST competition window (PDF pp. 1–2, 13).
- [x] Public individual GitHub repository named `RST_DevSprint_PrachiNayak`; GitHub API confirms `ricrbhopal` has write access (PDF p. 8; prompt 2).
- [x] At least five genuine meaningful commits with clear messages; six substantive implementation commits are pushed (PDF pp. 8–9).
- [x] Use React + Vite + JavaScript, Tailwind CSS, Lucide React; ASP.NET Core API, C#, .NET; PostgreSQL, EF Core/Npgsql; JWT; Swagger/OpenAPI; Postman; Git/GitHub (PDF pp. 6–7, 9; prompt 2).
- [x] Use Controllers/Services/Data layers, DI, DTOs, async operations, REST, server validation, centralized errors, EF migrations (PDF p. 6).

### Authentication and access control

- [x] Email/password login with JWT-protected APIs (PDF p. 3).
- [x] Administrator, Examiner, Student roles and backend enforcement (PDF pp. 3, 6).
- [ ] Administrator can create, update, deactivate, activate, and view user accounts (PDF p. 3; prompt 2).
- [ ] PasswordHasher, active-account checks, no public privileged registration, JWT signature/issuer/audience/expiry validation (prompt 2 and additional requirements).
- [ ] Examiner resource ownership; student isolation to assigned exams, own attempts, and own published results (PDF pp. 3, 5–6).
- [ ] Login and monitoring rate limits; restrictive CORS (additional requirements).

### Subjects, questions and immutability

- [ ] Authorized subject CRUD (PDF p. 4).
- [ ] Question CRUD, subject filtering/search, marks, Easy/Medium/Hard (PDF p. 4; prompt 2).
- [x] Exactly four options and one correct answer per MCQ (PDF p. 4).
- [x] Correct answers never appear in student-facing responses, nested DTOs, or option metadata (PDF p. 4; additional requirements).
- [ ] Published/attempted exam questions, options, marks, and correct answers are immutable (prompt 2; additional requirements).

### Examinations, timing and attempts

- [x] Configure exam title, description/instructions, subject, questions, total/passing marks, UTC start/end, optional duration, assignments, publication status (PDF p. 4).
- [x] Server rejects a start before the window with HTTP 409; Newman verified a published future exam cannot be started early. End-boundary handling is covered by the earlier unit suite (PDF pp. 4–5, 13).
- [x] Use injectable `TimeProvider`; persist deadline = earlier of scheduled end and start + duration; scheduled end when no duration is configured (PDF p. 4; additional requirements).
- [x] BackgroundService auto-finalizes expired attempts; the one-minute PostgreSQL-backed run produced `AutoFinalized` and one `Automatic` result. Startup recovery was not separately exercised (PDF pp. 4, 13).
- [ ] Reject late answers even if background worker is delayed; prevent finalized-attempt changes/reopening (prompt 2; additional requirements).
- [ ] Validate assigned student, exam question membership, and selected option/question membership (additional requirements).
- [ ] Transactions/concurrency protection across saving answers, manual submit, and automatic finalization; unique attempt/answer/result constraints (prompt 2; additional requirements).

### Student experience, evaluation, monitoring and dashboards

- [x] Student list, instructions, navigation, answer status, server timer, save status, confirmed submit, refresh/reconnect restoration (PDF p. 5; prompt 2). Edge browser testing started and resumed the persisted attempt, saved answers, and submitted it.
- [x] Evaluate MCQs server-side; calculate marks, percent, pass/fail, correct/incorrect/unanswered, submission mode/time; unanswered receive zero (PDF p. 5; prompt 2). Newman checked score fields and zero for unanswered questions; Edge result values matched the saved answers.
- [x] One result remained after repeat submission; staff publication and Student visibility were verified in Newman and Edge. Concurrent duplicate-finalization races remain pending (PDF p. 5).
- [ ] Monitor tab, focus, fullscreen, copy, paste, and context menu events; record event, server time, user/exam/attempt, warning (PDF p. 5).
- [x] Show activity logs/counts only to authorized staff; describe monitoring as best-effort review signals. Newman verified event capture and owning Examiner review; the UI disclosed human-review-only behavior (PDF pp. 5–6).
- [x] Database-backed admin/examiner/student dashboards; no fake data (PDF p. 6; prompt 1). Edge screenshots and live role dashboards show database counts.

### Database, security, testing and deliverables

- [x] PostgreSQL schema for Users, Subjects, Questions, QuestionOptions, Examinations, ExamQuestions, ExamAssignments, ExamAttempts, StudentAnswers, ExamResults, ExamActivityLogs (PDF p. 7; prompt 2).
- [x] Foreign keys, indexes, uniqueness, UTC timestamps, applied migration and idempotent Development seed (prompt 2).
- [x] Demo users, sample subjects, at least 10 meaningful questions and usable exams (prompt 2).
- [x] No credential/token/private-key patterns in 141 tracked/non-ignored files or 323 reachable Git objects; local `.env.local` remains ignored and absent from Git history. Sample configs use placeholders and Postman password/token fields are blank (PDF p. 12; prompt 2).
- [x] Swagger JWT support; importable Postman collection for all endpoint families and negative cases (PDF pp. 6–7, 12).
- [x] README, architecture, ER, API, setup, screenshots, demo account instructions, limitations and viva guide (PDF pp. 9–12; prompt 2). The API document records actual migration, seed, Newman and worker outcomes.
- [ ] Focused xUnit timing, answer, evaluation, ownership, confidentiality tests; PostgreSQL integration tests where practical (additional requirements).
- [x] Execute and record actual checks; do not report unrun tests as passed (PDF pp. 7, 14).
- [x] End-to-end workflow: admin, examiner, student, persisted answers, activity recording/review, automatic finalization, results, access denial, Swagger/Postman, PostgreSQL and Git history (PDF p. 14; prompt 2). Concurrent-writer and restart checks remain pending with the backend specialist.
