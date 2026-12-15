# ExamSphere Requirements Checklist

Status rule: do not mark a requirement verified until its code exists and supporting build/test evidence is recorded. Page numbers refer to `RST_DevSprint_Problem_Statement.pdf`; prompt-specific items are labeled separately.

## Implementation, evidence and status tracking

| Requirement | PDF reference | Code location (current/planned) | Test/verification evidence | Status |
|---|---|---|---|---|
| Original working React frontend and ASP.NET backend | pp. 2, 6 | `frontend/src/App.jsx`, `frontend/src/components/`, `backend/` | Backend build passed; frontend build/lint passed; `/api/health` and Swagger returned 200. Database-backed frontend workflow still pending. | Source implemented; end-to-end database verification pending |
| Authentication, three roles, user admin, backend authorization | p. 3 | `backend/Controllers/AuthController.cs`, `UsersController.cs`, `backend/Services/AuthService.cs`, `UserService.cs`, `backend/Program.cs` | Build passed; unauthenticated user route returned 401 ProblemDetails; invalid login DTO returned 400. Successful DB login/deactivation checks pending. | Code implemented; DB behavior unverified |
| Subjects and four-option MCQs, correct-answer confidentiality | p. 4 | `backend/Controllers/SubjectsController.cs`, `QuestionsController.cs`, `backend/Services/SubjectService.cs`, `QuestionService.cs`, `backend/DTOs/` | Build passed; PostgreSQL CRUD and answer-leak checks pending. | Code implemented; DB behavior unverified |
| Exam configuration, scheduling, assignment, publication, server timing | p. 4 | `backend/Controllers/ExamsController.cs`, `backend/Services/ExamService.cs`, `backend/Services/ExamRules.cs` | Build passed; 34/34 xUnit passed including deadline and eligibility boundaries; Swagger routes and unauthenticated 401 checked. PostgreSQL CRUD/publication/attempt persistence pending. | Backend management and attempt APIs implemented; DB verification pending |
| Student attempt UI, persisted answers, resume, submission | p. 5 | `frontend/src/components/StudentExamsView.jsx`, `ExamAttemptView.jsx`, `backend/Controllers/ExamAttemptsController.cs`, `StudentExamsController.cs`, `backend/Services/ExamAttemptService.cs` | Frontend build/lint and 34/34 unit tests passed; Swagger route and anonymous-auth checks passed. PostgreSQL persistence/concurrency and browser E2E pending. | Frontend/backend source implemented; DB verification pending |
| Evaluation, unique result, result access/publication | p. 5 | `backend/Services/ExamEvaluationRules.cs`, `ExamAttemptService.cs`, `ResultService.cs`, `backend/Controllers/ResultsController.cs` | Scoring/zero-unanswered unit tests passed; result uniqueness constraint is in the initial migration. PostgreSQL finalization/publication flow pending. | Backend evaluation and result APIs implemented; DB verification pending |
| Browser activity capture and authorized monitoring | pp. 5–6 | `frontend/src/hooks/useExamMonitoring.js`, `ExamAttemptView.jsx`, `ExamsView.jsx`, `backend/Controllers/MonitoringController.cs`, `backend/Services/MonitoringService.cs` | Build/lint passed; protected route is present in Swagger; anonymous POST returned 401 ProblemDetails. PostgreSQL event persistence is unverified. | Source implemented; DB behavior pending |
| Database-backed role dashboards | p. 6 | `backend/Controllers/DashboardsController.cs`, `backend/Services/DashboardService.cs`, `frontend/src/components/DashboardView.jsx` | Build/lint passed; Swagger route exists; anonymous admin dashboard returned 401 ProblemDetails. Counts cannot be checked without PostgreSQL. | Source implemented; DB behavior pending |
| Controllers/services/data separation, DTOs, DI, async, errors, migrations | p. 6 | `backend/Controllers/`, `Services/`, `Data/`, `Middleware/`, `Migrations/` | Build passed; InitialCreate migration generated, not applied. | Partial; schema application pending |
| Swagger/OpenAPI and Postman endpoint collection/scenarios | pp. 6–7 | `backend/Program.cs`, `API-CONTRACTS.md`, `postman/ExamSphere.postman_collection.json`, `postman/ExamSphere.postman_environment.json` | Swagger JSON returned 200; collection has 27 ordered workflow/negative-case requests and both JSON files parse. Collection has not been run because PostgreSQL is not initialized. | Collection authored; execution pending |
| Focused xUnit tests and PostgreSQL integration tests | additional requirements | `tests/ExamSphere.Api.Tests/`, `backend/Services/`, `backend/Data/` | xUnit v3: 34 tests passed for MCQ rules, hashing, eligibility/deadlines, scoring, access, student DTO confidentiality, seed data validity and config-key mapping. PostgreSQL concurrency/integration tests remain unrun because no DB login is configured. | Partial; critical DB evidence pending |
| Suggested relational schema and constraints | p. 7 | `backend/Models/`, `Data/ApplicationDbContext.cs`, `Migrations/20261215063249_InitialCreate.cs`, `backend/Data/DemoDataSeeder.cs` | Migration/seed source compiled; seed data and dotenv mapping unit-tested. At 2:20 PM IST PostgreSQL services run and port 5432 listens. The ignored `backend/.env.local` has placeholders only; migration/seed execution is pending. Setup steps are documented in `docs/POSTGRESQL-LOCAL-SETUP.md`. | Schema/seed source implemented; DB application blocked on local credentials |
| Repository created within 24h; public individual repo; 5+ meaningful commits; organizer invite | pp. 8–9 | GitHub repository and commit history | Public repo `peehu06/RST_DevSprint_PrachiNayak` and six substantive implementation commits are pushed. GitHub API reports `created_at=2026-12-15T05:41:33Z`; `ricrbhopal` permission endpoint reports `write` as of 2:18 PM IST. Exact official release timestamp is unavailable, so the 24-hour comparison remains unresolved. | Public repo, commit count and collaborator verified; release-window evidence pending |
| README contents and screenshots | pp. 9–10 | `README.md`, `screenshots/login-pre-database.png` | README covers stack, status, setup, tests, API/architecture/ER links and includes an actual Microsoft Edge login render. Interactive browser checks confirm required Email and Password fields; authentication and other feature screenshots require PostgreSQL-backed verification. | Partial; login page and client-side required fields verified; functional screenshots pending |
| Required docs and environment examples | p. 11 | `API-CONTRACTS.md`, `THIRD_PARTY_NOTICES.md`, `JUDGE-PREPARATION.md`, `docs/API-DOCUMENTATION.md`, `docs/ARCHITECTURE.md`, `docs/ER-DIAGRAM.md`, `docs/HOW-TO-RUN.md`, `docs/POSTGRESQL-LOCAL-SETUP.md`, `.env.example` files | Required API reference and local database setup guide now exist and are linked from README/setup docs. Screenshot/evaluation artifacts and live DB verification remain pending. | Documentation source complete; runtime evidence/screenshots pending |
| Deliverables and no exposed secrets | p. 12 | Root and subfolder docs/config | No actual secrets in staged config; final scan pending | Partial |
| Server enforcement, recovery, reliable small implementation | p. 13 | `backend/BackgroundServices/AttemptFinalizationWorker.cs`, `backend/Services/ExamAttemptService.cs` | Worker recovery scan and deadline enforcement implemented; database-backed worker/restart behavior pending. | Code implemented; DB behavior unverified |
| Success workflow and explainable code | p. 14 | `JUDGE-PREPARATION.md`, application code and demo docs | Judge guide documents implemented source and explicitly lists DB/demo blockers. Full end-to-end workflow not yet verified. | Partial; database demo pending |

## Detailed acceptance checklist

### Project rules and architecture

- [ ] Original, working frontend and backend completed within the 8-hour competition window (PDF pp. 2, 13).
- [x] Public individual GitHub repository named `RST_DevSprint_PrachiNayak`; GitHub API confirms `ricrbhopal` has write access (PDF p. 8; prompt 2).
- [x] At least five genuine meaningful commits with clear messages; six substantive implementation commits are pushed (PDF pp. 8–9).
- [ ] Use React + Vite + JavaScript, Tailwind CSS, Lucide React; ASP.NET Core API, C#, .NET; PostgreSQL, EF Core/Npgsql; JWT; Swagger/OpenAPI; Postman; Git/GitHub (PDF pp. 6–7, 9; prompt 2).
- [ ] Use Controllers/Services/Data layers, DI, DTOs, async operations, REST, server validation, centralized errors, EF migrations (PDF p. 6).

### Authentication and access control

- [ ] Email/password login with JWT-protected APIs (PDF p. 3).
- [ ] Administrator, Examiner, Student roles and backend enforcement (PDF pp. 3, 6).
- [ ] Administrator can create, update, deactivate, activate, and view user accounts (PDF p. 3; prompt 2).
- [ ] PasswordHasher, active-account checks, no public privileged registration, JWT signature/issuer/audience/expiry validation (prompt 2 and additional requirements).
- [ ] Examiner resource ownership; student isolation to assigned exams, own attempts, and own published results (PDF pp. 3, 5–6).
- [ ] Login and monitoring rate limits; restrictive CORS (additional requirements).

### Subjects, questions and immutability

- [ ] Authorized subject CRUD (PDF p. 4).
- [ ] Question CRUD, subject filtering/search, marks, Easy/Medium/Hard (PDF p. 4; prompt 2).
- [ ] Exactly four options and one correct answer per MCQ (PDF p. 4).
- [ ] Correct answers never appear in student-facing responses, nested DTOs, or option metadata (PDF p. 4; additional requirements).
- [ ] Published/attempted exam questions, options, marks, and correct answers are immutable (prompt 2; additional requirements).

### Examinations, timing and attempts

- [ ] Configure exam title, description/instructions, subject, questions, total/passing marks, UTC start/end, optional duration, assignments, publication status (PDF p. 4).
- [ ] Server rejects start before the window and at/after its end (PDF pp. 4–5, 13).
- [ ] Use injectable `TimeProvider`; persist deadline = earlier of scheduled end and start + duration; scheduled end when no duration is configured (PDF p. 4; additional requirements).
- [ ] BackgroundService auto-finalizes expired attempts and recovers overdue attempts at startup (PDF pp. 4, 13).
- [ ] Reject late answers even if background worker is delayed; prevent finalized-attempt changes/reopening (prompt 2; additional requirements).
- [ ] Validate assigned student, exam question membership, and selected option/question membership (additional requirements).
- [ ] Transactions/concurrency protection across saving answers, manual submit, and automatic finalization; unique attempt/answer/result constraints (prompt 2; additional requirements).

### Student experience, evaluation, monitoring and dashboards

- [ ] Student list, instructions, navigation, answer status, server timer, save status, confirmed submit, refresh/reconnect restoration (PDF p. 5; prompt 2).
- [ ] Evaluate MCQs server-side; calculate marks, percent, pass/fail, correct/incorrect/unanswered, submission mode/time; unanswered receive zero (PDF p. 5; prompt 2).
- [ ] Exactly one result per attempt; staff review/publish; students read only their published own result (PDF p. 5).
- [ ] Monitor tab, focus, fullscreen, copy, paste, and context menu events; record event, server time, user/exam/attempt, warning (PDF p. 5).
- [ ] Show activity logs/counts only to authorized staff; describe monitoring as best-effort review signals (PDF pp. 5–6).
- [ ] Database-backed admin/examiner/student dashboards; no fake data (PDF p. 6; prompt 1).

### Database, security, testing and deliverables

- [ ] PostgreSQL schema for Users, Subjects, Questions, QuestionOptions, Examinations, ExamQuestions, ExamAssignments, ExamAttempts, StudentAnswers, ExamResults, ExamActivityLogs (PDF p. 7; prompt 2).
- [ ] Foreign keys, indexes, uniqueness, UTC timestamps, migrations, idempotent development seed (prompt 2).
- [ ] Demo users, sample subjects, at least 10 meaningful questions and usable exams (prompt 2).
- [ ] No credentials/secrets/tokens in Git; no production secrets in sample configs (PDF p. 12; prompt 2).
- [ ] Swagger JWT support; importable Postman collection for all endpoint families and negative cases (PDF pp. 6–7, 12).
- [ ] README, architecture, ER, API, setup, screenshots, demo account instructions, limitations, viva guide (PDF pp. 9–12; prompt 2).
- [ ] Focused xUnit timing, answer, evaluation, ownership, confidentiality tests; PostgreSQL integration tests where practical (additional requirements).
- [ ] Execute and record actual checks; do not report unrun tests as passed (PDF pp. 7, 14).
- [ ] End-to-end workflow: admin, examiner, student, persisted answers, monitoring, automatic finalization, results, access denial, Swagger/Postman, DB, and Git history (PDF p. 14; prompt 2).
