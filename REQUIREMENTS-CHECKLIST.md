# ExamSphere Requirements Checklist

Status rule: keep an item unchecked until the implementation exists and has been verified. Source page numbers refer to `RST_DevSprint_Problem_Statement.pdf`; extra constraints come from the supplied `prompt 2.txt` and `promt 1.txt`.

## Project rules and architecture

- [ ] Original, working frontend and backend completed within the competition's 8-hour development window (PDF pp. 2, 13).
- [ ] Participant's own public GitHub repository is named `RST_DevSprint_PrachiNayak`; add or verify organizer `ricrbhopal` as collaborator (PDF p. 8; prompt 2).
- [ ] At least five meaningful, truthful commits; no fabricated or bulk-final history (PDF pp. 8–9; prompt 2).
- [ ] Required stack and structure: React + Vite + JavaScript, Tailwind CSS, Lucide React; ASP.NET Core Web API, C#, .NET; PostgreSQL, EF Core/Npgsql; JWT; Swagger/OpenAPI; Postman; Git/GitHub (PDF pp. 6–7, 9; prompt 2).
- [ ] Layered Controllers/Services/Data architecture, dependency injection, DTOs, async database calls, REST conventions, validation, centralized errors, EF migrations (PDF p. 6).
- [ ] Use the official PDF as requirements source of truth; document prompt-specific choices. (The PDF permits .NET 8 or .NET 10; .NET 10 is selected because it is installed and supported.)

## Authentication and user management

- [ ] Email/password login with JWT-protected APIs (PDF p. 3).
- [ ] Administrator, Examiner, and Student roles with backend-enforced access control (PDF pp. 3, 6).
- [ ] Administrator can create, update, deactivate, and view accounts (PDF p. 3; prompt 2).
- [ ] Passwords are securely hashed; privileged roles cannot be self-registered; deactivated accounts cannot authenticate (prompt 2).
- [ ] Examiner access is limited to authorized examinations, subjects, students, results, and activity logs; students can access only their own assigned attempts and published results (PDF pp. 3, 5–6; prompt 2).

## Subjects and question bank

- [ ] Authorized subject create/read/update/deactivate or delete operations (PDF p. 4).
- [ ] Question CRUD, subject filtering/search, marks and Easy/Medium/Hard difficulty (PDF p. 4; prompt 2).
- [ ] MCQs have exactly four options and exactly one correct answer (PDF p. 4).
- [ ] Correct answers never appear in student-facing exam responses (PDF p. 4).
- [ ] Changes cannot rewrite the historical questions/results of published or attempted exams (prompt 2).

## Examinations and scheduling

- [ ] Examiners configure title, description/instructions, subject, questions, total/passing marks, start/end times, optional duration, assignments, and publication status (PDF p. 4).
- [ ] Backend blocks attempts before start and at/after end; eligible assigned students can start when the window opens (PDF pp. 4–5, 13).
- [ ] Backend server time is authoritative; timestamps are UTC; UI presents configured local time (PDF p. 4).
- [ ] Per-attempt deadline is the earlier of the scheduled end and attempt start plus optional duration (PDF p. 4; prompt 2).
- [ ] Expired attempts automatically finalize in a server-side background service, including overdue attempts recovered after restart; browser countdown is display-only (PDF pp. 4, 13; prompt 2).
- [ ] Deadline and assignment/publication eligibility are validated on every relevant API request (prompt 2).

## Student exam flow and evaluation

- [ ] Student dashboard lists assigned upcoming, available, and completed exams with eligibility status (PDF p. 5; prompt 2).
- [ ] Exam UI displays instructions, questions/options, navigation, answered state, server-based timer, save status, and confirmed manual submission (PDF p. 5; prompt 2).
- [ ] Answers persist to PostgreSQL, restore after refresh/reconnect, and cannot be changed after deadline/finalization (PDF p. 5; prompt 2).
- [ ] Server evaluates MCQs and calculates marks, percentage, pass/fail, correct/incorrect/unanswered counts, and submission mode/time; unanswered defaults to zero (PDF p. 5; prompt 2).
- [ ] Manual and automatic finalization are concurrency-safe and produce at most one result per attempt (PDF p. 5; prompt 2).
- [ ] Students see only their own published results; examiners see their managed exams; admins can see all (PDF p. 5).

## Browser activity monitoring

- [ ] Record tab visibility changes, focus loss, fullscreen exits, copy, paste, and context-menu events during active attempts (PDF p. 5).
- [ ] Persist server-received time, student/exam/attempt identity, event type, and whether a warning was shown (PDF p. 5).
- [ ] Validate attempt ownership and active status; show suitable student warnings; limit duplicate/noisy requests (prompt 2).
- [ ] Present activity logs/counts to authorized examiners; describe monitoring as best-effort review evidence, not cheating prevention (PDF pp. 5–6).

## Dashboards

- [ ] Admin dashboard uses database-backed student/examiner/exam counts, schedule status, participation, pass/fail summaries, and recent activity (PDF p. 6).
- [ ] Examiner dashboard shows only managed exams/students and their question, assignment, attempt, results, and activity summaries (PDF p. 6; prompt 2).
- [ ] Student dashboard shows assigned exams, status, and own published results (prompt 2).
- [ ] No fake dashboard statistics or placeholder mock APIs (prompt 1).

## Database, seed data, and security

- [ ] PostgreSQL schema includes Users, Subjects, Questions, QuestionOptions, Examinations, ExamQuestions, ExamAssignments, ExamAttempts, StudentAnswers, ExamResults, and ExamActivityLogs (PDF p. 7; prompt 2).
- [ ] Foreign keys, indexes, uniqueness constraints, UTC timestamps, migrations, and idempotent development seed data (prompt 2).
- [ ] Development seed includes demo admin/examiner/student, subjects, at least 10 meaningful MCQs, and usable upcoming/current/short-duration exams (prompt 2).
- [ ] No real passwords, JWT secrets, tokens, or private connection strings in Git; environment examples contain placeholders only (PDF p. 12; prompt 2).
- [ ] Secure defaults, server validation, SQL-injection-safe data access, and centralized error handling (PDF p. 12).

## API, documentation, and delivery

- [ ] Swagger/OpenAPI documents endpoints and supports JWT authorization (PDF pp. 6, 12).
- [ ] Importable Postman collection covers auth, users, subjects, questions, exams/assignments, attempts/answers, results, monitoring, and dashboards (PDF pp. 7, 12).
- [ ] Postman demonstration includes success, unauthorized, invalid input, out-of-window start, and finalized-attempt submit cases (PDF p. 7).
- [ ] README covers problem, features, stack, prerequisites/setup, API, screenshots, schema, and future improvements (PDF pp. 9–10).
- [ ] `docs/API-DOCUMENTATION.md`, `ER-DIAGRAM.md`, `ARCHITECTURE.md`, and `HOW-TO-RUN.md` exist and are accurate (PDF p. 11).
- [ ] EF migrations, working app, demo account setup, architecture explanation, and source are delivered (PDF p. 12).
- [ ] Beginner-friendly Hinglish explanations and viva/demo guide reflect implemented code (prompt 2).
- [ ] Relevant frontend/backend build and requested scenario checks are run; report only actual results (PDF pp. 7, 14; prompt 2).
- [ ] End-to-end workflow is demonstrated: admin creates accounts; examiner creates questions/exam/assignment; student attempts/saves/refreshes; server auto-finalizes; examiner reviews/publishes; student sees own result; unauthorized operations fail (PDF p. 14; prompt 2).
