# ExamSphere Requirements Checklist

Status rule: do not mark a requirement verified until its code exists and supporting build/test evidence is recorded. Page numbers refer to `RST_DevSprint_Problem_Statement.pdf`; prompt-specific items are labeled separately.

## Implementation, evidence and status tracking

| Requirement | PDF reference | Code location (current/planned) | Test/verification evidence | Status |
|---|---|---|---|---|
| Original working React frontend and ASP.NET backend | pp. 2, 6 | frontend/src/App.jsx, frontend/src/components/, frontend/index.html, backend/ | Candidate build/publish completed with zero errors; 34/34 unit tests, 12/12 PostgreSQL integration tests, frontend build/lint, health/readiness/Swagger and both Newman collections passed. Edge previously exercised all three roles and the exam/result workflow. | Candidate API/database regression verified; final manual Edge monitoring-event check awaits participant |
| Authentication, three roles, user admin, backend authorization | p. 3 | backend/Controllers/AuthController.cs, UsersController.cs, backend/Services/AuthService.cs, UserService.cs, backend/Program.cs | All three seed accounts logged in and `/api/auth/me` returned each matching role. Integration tests verified a deactivated account's existing JWT receives 401, cross-student and cross-examiner attempt access is denied, and non-owning examiner activity access is denied. | Three-role auth, deactivation and resource isolation verified; full account lifecycle matrix remains partial |
| Subjects and four-option MCQs, correct-answer confidentiality | p. 4 | backend/Controllers/SubjectsController.cs, QuestionsController.cs, backend/Services/SubjectService.cs, QuestionService.cs, backend/DTOs/ | Newman created a subject and two MCQs; asserted four options and one correct option, student answer-key confidentiality, and 400 ProblemDetails for a cross-question option. Full CRUD/search remains partial. | Create, validation and confidentiality workflow verified |
| Exam configuration, scheduling, assignment, publication, server timing | p. 4 | backend/Controllers/ExamsController.cs, backend/Services/ExamService.cs, backend/Services/ExamRules.cs | Newman and Edge created/assigned/published exams. The six-request collection verified a future exam returns 409 before its start. PostgreSQL integration tests verified a manual-submit/automatic-finalizer race and overdue-attempt recovery after API restart. | Main workflow, start-window boundary, concurrency and restart recovery verified |
| Student attempt UI, persisted answers, resume, submission | p. 5 | frontend/src/components/StudentExamsView.jsx, ExamAttemptView.jsx, backend/Controllers/ExamAttemptsController.cs, StudentExamsController.cs, backend/Services/ExamAttemptService.cs | Newman and Edge verified start/read/save/submit, persisted-answer resume and safe DTOs. PostgreSQL tests verified 12 simultaneous starts create one attempt, concurrent answer writes keep one row, and an answer blocked past its deadline is rejected while finalizing the attempt. | Main browser/API attempt workflow and PostgreSQL concurrency/deadline cases verified |
| Evaluation, unique result, result access/publication | p. 5 | backend/Services/ExamEvaluationRules.cs, ExamAttemptService.cs, ResultService.cs, backend/Controllers/ResultsController.cs | Newman verified zero marks for an unanswered question, Examiner publication and Student visibility. PostgreSQL tests verified ten concurrent manual submissions produce exactly one result and a manual-submit/auto-finalizer race leaves exactly one result. | Scoring, duplicate-result prevention, recovery and UI publication visibility verified |
| Browser activity capture and authorized monitoring | pp. 5–6 | frontend/src/hooks/useExamMonitoring.js, ExamAttemptView.jsx, ExamsView.jsx, backend/Controllers/MonitoringController.cs, backend/Services/MonitoringService.cs | Newman and integration tests recorded activity through the API and verified server receipt time plus PostgreSQL persistence. Existing Edge workflow showed the review-only notice. A fresh exam is ready for the participant's manual Edge-generated tab event check. | API monitoring persistence verified; manual Edge event persistence pending |
| Database-backed role dashboards | p. 6 | backend/Controllers/DashboardsController.cs, backend/Services/DashboardService.cs, frontend/src/components/DashboardView.jsx | Newman read Examiner and Student dashboards. Edge loaded Administrator, Examiner and Student dashboards showing database counts and PostgreSQL configured status. | All three dashboard paths verified |
| Controllers/services/data separation, DTOs, DI, async, errors, migrations | p. 6 | backend/Controllers/, Services/, Data/, Middleware/, Migrations/ | Backend build passed in the earlier milestone; InitialCreate is now applied to PostgreSQL; Newman confirmed ProblemDetails for invalid cross-question answer and role denial. | Source, migration and API flow verified |
| Swagger/OpenAPI and Postman endpoint collection/scenarios | pp. 6–7 | backend/Program.cs, API-CONTRACTS.md, postman/ExamSphere.postman_collection.json, postman/ExamSphere.postman_environment.json | Swagger JSON previously returned 200; the primary Newman run passed 27 requests and 55 assertions. The separate six-request collection passed 10 assertions for repeat submit, one result per attempt and pre-window rejection. Its duplicate `event` key was fixed so the date pre-request executes. | Both Postman collections verified |
| Focused xUnit tests and PostgreSQL integration tests | additional requirements | tests/ExamSphere.Api.Tests/, tests/ExamSphere.Api.IntegrationTests/, backend/Services/, backend/Data/ | Existing xUnit v3 suite passed 34/34. New integration suite passed 12/12 against a separate PostgreSQL 19 cluster/database, covering concurrency, lock contention, recovery, readiness and security. | Unit and real-PostgreSQL integration evidence verified |
| Suggested relational schema and constraints | p. 7 | backend/Models/, Data/ApplicationDbContext.cs, Migrations/20261215063249_InitialCreate.cs, backend/Data/DemoDataSeeder.cs | Created examsphere_db owned by examsphere_app and applied InitialCreate. Development seeder logged 3 accounts, 1 subject, 10 questions and 1 exam. Postman created and persisted a full attempt/result workflow. | PostgreSQL migration, seed and workflow verified |
| Repository created within 24h; public individual repo; 5+ meaningful commits; organizer invite | pp. 8–9 | GitHub repository and commit history | Public repo `peehu06/RST_DevSprint_PrachiNayak` and six substantive implementation commits are pushed. GitHub API reports `created_at=2026-12-15T05:41:33Z`; `ricrbhopal` permission endpoint reports `write`. The official PDF remains present/unchanged locally and is excluded by the existing `.gitignore`; its exact release timestamp is unavailable, so the 24-hour comparison remains unresolved. | Public repo, commit count and collaborator verified; release-window evidence pending |
| README contents and screenshots | pp. 9–10 | README.md, screenshots/ | Edge captured Administrator, Examiner and Student dashboards, question bank, exam attempt/answer save/resume, submission and published-result screens. README links the current captures and records the tested workflow. | Browser screenshots and README evidence present |
| Required docs and environment examples | p. 11 | API-CONTRACTS.md, THIRD_PARTY_NOTICES.md, JUDGE-PREPARATION.md, docs/API-DOCUMENTATION.md, docs/ARCHITECTURE.md, docs/ER-DIAGRAM.md, docs/HOW-TO-RUN.md, docs/POSTGRESQL-LOCAL-SETUP.md, .env.example files | Setup, architecture, ER, judge guide and API endpoint/role documentation are present. API docs record the actual migration, seed, Newman, worker and browser-result outcomes; 113 local Markdown links resolve and all Postman JSON parses. | Required documentation reviewed and examples validated |
| Deliverables and no exposed secrets | p. 12 | Root and subfolder docs/config | Final scan found no production credentials, JWTs, private keys, local environment files or database dumps in the current worktree. It identified one synthetic integration-test password in the preserved specialist commit history; the current fixture now generates its password at runtime. `.env.local` is ignored and absent from history; Newman template password/token values are empty. | No operational secrets tracked; one historical test-only value disclosed and retained to preserve commits |
| Server enforcement, recovery, reliable small implementation | p. 13 | backend/BackgroundServices/AttemptFinalizationWorker.cs, backend/Services/ExamAttemptService.cs | PostgreSQL tests verified one result during concurrent manual submissions, a manual/automatic finalization race, answer rejection after deadline while the attempt row is locked, and overdue recovery when the API starts again. | Deadline, concurrency, duplicate-result and restart recovery verified |
| Success workflow and explainable code | p. 14 | JUDGE-PREPARATION.md, application code and demo docs | Newman passed the full 27-request PostgreSQL workflow. Edge completed Student answer/save/submit and Examiner publication/Student visibility. PostgreSQL integration and unit suites passed. The final manual Edge-generated monitoring event and matching database row remain to be confirmed by the participant. | Main workflow and backend reliability verified; final browser-event evidence pending |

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
- [x] BackgroundService auto-finalizes expired attempts; the one-minute run produced `AutoFinalized` and one `Automatic` result, and PostgreSQL restart recovery finalized an overdue attempt after the API came back (PDF pp. 4, 13).
- [x] Reject an answer that acquires its row lock after the deadline; the test verified HTTP 409, no saved answer row and one automatic result. A finalized attempt cannot be changed (prompt 2; additional requirements).
- [x] Validate assigned student, exam question membership, and selected option/question membership; Newman and PostgreSQL authorization/negative-case checks passed (additional requirements).
- [x] PostgreSQL transactions and row locks serialize concurrent start, answer-save, manual-submit and automatic-finalization operations; integration tests verified one attempt/result and one answer row (prompt 2; additional requirements).

### Student experience, evaluation, monitoring and dashboards

- [x] Student list, instructions, navigation, answer status, server timer, save status, confirmed submit, refresh/reconnect restoration (PDF p. 5; prompt 2). Edge browser testing started and resumed the persisted attempt, saved answers, and submitted it.
- [x] Evaluate MCQs server-side; calculate marks, percent, pass/fail, correct/incorrect/unanswered, submission mode/time; unanswered receive zero (PDF p. 5; prompt 2). Newman checked score fields and zero for unanswered questions; Edge result values matched the saved answers.
- [x] One result remained after repeat submission; staff publication and Student visibility were verified in Newman and Edge. PostgreSQL tests verified concurrent manual submissions and a manual/automatic finalization race both leave one result (PDF p. 5).
- [ ] Monitor tab, focus, fullscreen, copy, paste, and context menu events; API persistence is verified. The participant's manual Edge-generated event test is pending; the saved ChatGPT in-app browser restriction is not bypassed (PDF p. 5).
- [x] Show activity logs/counts only to authorized staff; describe monitoring as best-effort review signals. Newman verified event capture and owning Examiner review; the UI disclosed human-review-only behavior (PDF pp. 5–6).
- [x] Database-backed admin/examiner/student dashboards; no fake data (PDF p. 6; prompt 1). Edge screenshots and live role dashboards show database counts.

### Database, security, testing and deliverables

- [x] PostgreSQL schema for Users, Subjects, Questions, QuestionOptions, Examinations, ExamQuestions, ExamAssignments, ExamAttempts, StudentAnswers, ExamResults, ExamActivityLogs (PDF p. 7; prompt 2).
- [x] Foreign keys, indexes, uniqueness, UTC timestamps, applied migration and idempotent Development seed (prompt 2).
- [x] Demo users, sample subjects, at least 10 meaningful questions and usable exams (prompt 2).
- [x] No production credential, token, private key, local environment file or database dump is present in the current tracked worktree. The final scan disclosed one synthetic test-only password in preserved specialist history; it is not used by the application or primary database, and current integration tests generate a random value. `.env.local` remains ignored/absent from history; sample configs use placeholders and Postman template password/token fields are blank (PDF p. 12; prompt 2).
- [x] Swagger JWT support; importable Postman collection for all endpoint families and negative cases (PDF pp. 6–7, 12).
- [x] README, architecture, ER, API, setup, screenshots, demo account instructions, limitations and viva guide (PDF pp. 9–12; prompt 2). The API document records actual migration, seed, Newman and worker outcomes.
- [x] Existing xUnit suite passed 34/34 and the new PostgreSQL integration suite passed 12/12 against the isolated test database, including concurrency, recovery, security and readiness cases (additional requirements).
- [x] Execute and record actual checks; do not report unrun tests as passed (PDF pp. 7, 14).
- [x] End-to-end workflow: admin, examiner, student, persisted answers, activity API recording/review, automatic finalization, results, access denial, Swagger/Postman, PostgreSQL and Git history; concurrent-writer and restart checks passed. The final manual Edge-generated monitoring event remains pending (PDF p. 14; prompt 2).
