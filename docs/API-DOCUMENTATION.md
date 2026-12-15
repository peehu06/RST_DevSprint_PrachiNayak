# ExamSphere API documentation

This document describes the existing ASP.NET Core controllers and DTO contracts. It is a route guide, not evidence that database-backed requests have passed. The canonical request/response detail is in [`../API-CONTRACTS.md`](../API-CONTRACTS.md), and the same routes are exposed through Swagger in Development.

## Base URL and authentication

- Local API base: `http://localhost:5080/api`
- Swagger UI in Development: `http://localhost:5080/swagger`
- Full health URL: `GET http://localhost:5080/api/health`.
- Full PostgreSQL readiness URL: `GET http://localhost:5080/api/health/ready`.
- Payloads and timestamps use JSON and ISO 8601 UTC values.
- Routes in the tables are relative to the `/api` base path. All routes require `Authorization: Bearer <accessToken>` except `GET /health`, `GET /health/ready` and `POST /auth/login`.
- Protected requests validate JWT signature, issuer, audience, expiration, active account status and current database role.
- Use `api/health` to check process liveness and connection-string configuration. `databaseConfigured: true` means a string is configured; it does not mean PostgreSQL connectivity succeeded. Use `api/health/ready` to run a real PostgreSQL `SELECT 1`; it returns `200` when the query succeeds and `503` when PostgreSQL is unavailable.

## Roles

| Role | Access |
|---|---|
| Administrator | User administration and all examination/content, monitoring, result and dashboard scopes. |
| Examiner | Own subjects/questions/exams, assignments, activity and results for subjects they own. |
| Student | Assigned published exams, own attempts/answers and own published results. |

Controllers enforce role attributes. Services additionally check resource ownership, assignment and attempt/student identity.

## Common error responses

Errors use `application/problem+json` and RFC Problem Details fields. Validation failures are 400; unauthenticated requests are 401; authenticated role/permission failures are 403; hidden or inaccessible resources may return 404; invalid state/deadline requests return 409; rate limiting returns 429 with `Retry-After`; unexpected failures return a safe 500 body with `traceId`.

```json
{
  "type": "about:blank",
  "title": "Request conflict",
  "status": 409,
  "detail": "The answer arrived at or after the examination deadline.",
  "instance": "/api/attempts/12/answers/25",
  "traceId": "00-..."
}
```

## Endpoint reference

### Health and authentication

| Method | Route | Access | Description |
|---|---|---|---|
| GET | `/health` | Public | API liveness and DB-configuration flag. |
| GET | `/health/ready` | Public | PostgreSQL readiness query; `200` when `SELECT 1` succeeds and safe Problem Details `503` when the database is unavailable. |
| POST | `/auth/login` | Public, 5/minute/IP | Verify email/password and return Bearer token plus current user summary. |
| GET | `/auth/me` | Any active account | Return current user identity/role from validated claims. |

Login request:

```json
{ "email": "admin@example.test", "password": "<local-password>" }
```

Illustrative successful login response (tokens from a real run must remain local):

```json
{
  "accessToken": "<jwt>",
  "tokenType": "Bearer",
  "expiresAtUtc": "2026-12-15T09:30:00Z",
  "user": { "id": 1, "fullName": "Demo Administrator", "email": "admin@example.test", "role": "Administrator" }
}
```

### Users, subjects and questions

| Method | Route | Access | Description |
|---|---|---|---|
| GET | `/users?role=&search=` | Administrator | List/filter account summaries. |
| POST | `/users` | Administrator | Create active Student, Examiner or Administrator; password is hashed. |
| GET | `/users/{id}` | Administrator | Read account summary. |
| PUT | `/users/{id}` | Administrator | Change name/email/role and optionally password. |
| POST | `/users/{id}/activate` | Administrator | Activate account. |
| POST | `/users/{id}/deactivate` | Administrator | Deactivate account; cannot deactivate self or the last active Administrator. |
| GET/POST | `/subjects` | Administrator; Examiner | List owned subjects or create one. |
| GET/PUT/DELETE | `/subjects/{id}` | Administrator; owning Examiner | Read, update or soft-deactivate subject. |
| GET | `/questions?subjectId=&difficulty=&search=` | Administrator; Examiner | List/filter staff question DTOs. Correct-answer metadata is staff-only. |
| POST | `/questions` | Administrator; owning Examiner | Create an MCQ with exactly four distinct options and one correct option. |
| GET/PUT/DELETE | `/questions/{id}` | Administrator; owning Examiner | Read, update or archive an unlocked question. |

### Exams and assignments

| Method | Route | Access | Description |
|---|---|---|---|
| GET/POST | `/exams` | Administrator; Examiner | List manageable exams or create a draft. Total marks are calculated from stored question marks. |
| GET/PUT | `/exams/{examId}` | Administrator; owning Examiner | Read/update editable draft. |
| PUT | `/exams/{examId}/assignments` | Administrator; owning Examiner | Replace active Student assignments; rejects duplicate/invalid Student IDs. |
| GET | `/exams/{examId}/assignments` | Administrator; owning Examiner | List assignments. |
| POST | `/exams/{examId}/publish` | Administrator; owning Examiner | Validate and publish a draft with active questions and assignments. |
| POST | `/exams/{examId}/unpublish` | Administrator; owning Examiner | Unpublish if no attempt has started. First publication still locks content. |

Exam create request:

```json
{
  "title": "Mathematics assessment",
  "description": "Practice assessment",
  "instructions": "Choose one answer per question.",
  "subjectId": 2,
  "questionIds": [10, 11],
  "passingMarks": 1,
  "startsAtUtc": "2026-12-16T08:00:00Z",
  "endsAtUtc": "2026-12-16T10:00:00Z",
  "durationMinutes": 45
}
```

The exam must end after it starts; every question must be active and belong to that subject; the passing mark cannot exceed the API-calculated total. Once published or attempted, questions/options/marks/schedule/assignments cannot be edited.

### Student attempts and results

| Method | Route | Access | Description |
|---|---|---|---|
| GET | `/student/exams` | Student | List assigned published exams and existing attempt status/deadline. |
| POST | `/exams/{examId}/attempts/start` | Assigned Student | Start one attempt or resume the existing active attempt. |
| GET | `/attempts/{attemptId}` | Owning Student; authorized staff | Read safe attempt DTO; student options contain only ID/text/order. |
| PUT | `/attempts/{attemptId}/answers/{questionId}` | Owning Student | Save `{ "selectedOptionId": 44 }`; send null to clear. |
| POST | `/attempts/{attemptId}/submit` | Owning Student | Finalize and return submission receipt. |
| GET | `/results` | All three roles, scoped | Admin all; Examiner owned exams; Student own published results. |
| GET | `/attempts/{attemptId}/result` | Owning Student (published only); authorized staff | Read one role-scoped result. |
| POST | `/results/{resultId}/publish` | Administrator; owning Examiner | Release calculated result to the Student. |

The API persists each attempt deadline using server `TimeProvider`: `min(scheduled end, start + duration)`, or scheduled end when duration is absent. Answer saving verifies exact exam-question and option-question membership. At or after the persisted deadline, it finalizes automatically, commits the result and returns 409 without saving the late answer. Unanswered questions score zero. The database unique index permits one result per attempt.

Answer-save request and illustrative response:

```http
PUT /api/attempts/9/answers/10
Authorization: Bearer <accessToken>
Content-Type: application/json
```

```json
{ "selectedOptionId": 44 }
```

```json
{ "questionId": 10, "selectedOptionId": 44, "savedAtUtc": "2026-12-15T09:10:00Z" }
```

### Monitoring and dashboards

| Method | Route | Access | Description |
|---|---|---|---|
| POST | `/attempts/{attemptId}/activity` | Owning active Student, 60/minute/user+attempt | Record a disclosed browser activity signal using server receipt time. |
| GET | `/exams/{examId}/activity?studentId=` | Administrator; owning Examiner | Read authorized review events. |
| GET | `/dashboards/admin` | Administrator | Counts in administrator scope. |
| GET | `/dashboards/examiner` | Examiner | Counts restricted to owned subjects/exams. |
| GET | `/dashboards/student` | Student | Counts for own assignments, attempts and published results. |

Activity events are `TabHidden`, `WindowBlurred`, `FullscreenExited`, `CopyAttempted`, `PasteAttempted`, and `ContextMenuOpened`. They are best-effort human-review signals, not proof of misconduct and do not automatically penalize a Student.

## Representative request/response examples

All examples use `http://localhost:5080/api`. Protected routes require `Authorization: Bearer <accessToken>` from the login response. Example IDs and timestamps are illustrative.

Create a role account as an Administrator:

```http
POST /api/users
Content-Type: application/json
Authorization: Bearer <administrator-token>
```

```json
{ "fullName": "Demo Examiner", "email": "examiner@example.test", "password": "<local-password>", "role": "Examiner" }
```

```json
{ "id": 2, "fullName": "Demo Examiner", "email": "examiner@example.test", "role": "Examiner", "isActive": true, "createdAtUtc": "2026-12-15T08:00:00Z" }
```

Create a subject and a four-option MCQ as an Examiner:

```http
POST /api/subjects
Authorization: Bearer <examiner-token>
Content-Type: application/json
```

```json
{ "name": "Mathematics", "description": "Algebra practice" }
```

```json
{ "id": 3, "name": "Mathematics", "description": "Algebra practice", "ownerUserId": 2, "isActive": true, "createdAtUtc": "2026-12-15T08:01:00Z" }
```

```http
POST /api/questions
Authorization: Bearer <examiner-token>
Content-Type: application/json
```

```json
{
  "subjectId": 3,
  "text": "What is 2 + 2?",
  "marks": 1,
  "difficulty": "Easy",
  "options": [
    { "text": "3", "isCorrect": false },
    { "text": "4", "isCorrect": true },
    { "text": "5", "isCorrect": false },
    { "text": "6", "isCorrect": false }
  ]
}
```

The authorized staff response contains option IDs and `isCorrect`; student attempt responses contain only option ID, text and order.

Assign a Student and record an activity event:

```http
PUT /api/exams/4/assignments
Authorization: Bearer <examiner-token>
Content-Type: application/json
```

```json
{ "studentIds": [7] }
```

```json
[{ "id": 5, "examinationId": 4, "studentId": 7, "studentFullName": "Demo Student", "studentEmail": "student@example.test", "isActive": true, "assignedAtUtc": "2026-12-15T08:02:00Z" }]
```

```http
POST /api/attempts/9/activity
Authorization: Bearer <student-token>
Content-Type: application/json
```

```json
{ "eventType": "TabHidden", "warningShown": true }
```

```json
{ "id": 22, "examId": 4, "attemptId": 9, "studentId": 7, "studentFullName": "Demo Student", "eventType": "TabHidden", "receivedAtUtc": "2026-12-15T08:10:00Z", "warningShown": true }
```

A published result example:

```json
{
  "id": 12,
  "examAttemptId": 9,
  "examinationId": 4,
  "examTitle": "Mathematics assessment",
  "studentId": 7,
  "studentFullName": "Demo Student",
  "totalMarks": 10,
  "obtainedMarks": 8,
  "percentage": 80,
  "correctAnswers": 8,
  "incorrectAnswers": 1,
  "unansweredQuestions": 1,
  "isPassed": true,
  "isPublished": true,
  "submittedAtUtc": "2026-12-15T08:20:00Z",
  "submissionMode": "Manual",
  "calculatedAtUtc": "2026-12-15T08:20:00Z"
}
```

## Runtime verification evidence (2026-12-15)

The Development API was exercised against PostgreSQL 17 using the existing `examsphere_db` database and the `20261215063249_InitialCreate` EF migration. The app role connected successfully, and the Development seeder completed with three demo role accounts, one subject, ten questions and one published assigned exam. The API health route returned `200` with `status=ok` and `databaseConfigured=true`. Administrator, Examiner and Student each signed in successfully; protected `/auth/me` returned the matching role.

Newman ran the primary collection with **27/27 requests and 55/55 assertions passing**. The separate six-request requirements collection passed **6/6 requests and 10/10 assertions**. It verified idempotent repeat submission, exactly one result for the attempt, future exam creation/assignment/publication, and rejection of an early start with `409`. A separate one-minute exam completed through the hosted worker as `AutoFinalized`; its examiner result was `Automatic`, had one unanswered question scored at zero, and exactly one result row. Browser and submission evidence is tracked in [`PROGRESS.md`](../PROGRESS.md) and [`REQUIREMENTS-CHECKLIST.md`](../REQUIREMENTS-CHECKLIST.md).

A fresh Edge Student session then received three published results from `GET /api/results`; all three appeared in the “My results” table and the browser reported zero page errors. The current capture is [`screenshots/student-published-result.png`](../screenshots/student-published-result.png).

Final backend verification on `feature/backend-hardening` passed **34/34 existing unit tests** and **12/12 new PostgreSQL integration tests** against the isolated `examsphere_backend_hardening_test` database on a separate PostgreSQL 19 cluster. The integration suite covered concurrent starts and answer writes, concurrent manual submission, a manual-submit/automatic-finalizer race, one-result enforcement, an answer waiting past its deadline under a row lock, restart recovery, cross-user/owner authorization, deactivated JWT rejection, correct-answer confidentiality, monitoring API event persistence, and readiness success plus database-unavailable `503`. The API built and published with zero errors. No migration was added or changed, and the existing `examsphere_db` was not used or reset by these tests.

The final integration candidate was then started on a separate local API port against the existing PostgreSQL 17 `examsphere_db`, with seeding disabled. `/api/health`, `/api/health/ready` and the Swagger JSON endpoint returned HTTP 200; fresh Administrator, Examiner and Student logins succeeded. The React frontend passed `npm run build` and `npm run lint`. The candidate Postman rerun passed **27/27 requests and 55/55 assertions**; the edge-case collection passed **6/6 requests and 10/10 assertions**, with zero failures in either final run. The initial rerun hit the configured five-login-per-minute rate limit, then the clean rerun passed after the limit window cleared.

The monitoring integration test posted an activity event through the API and verified the saved PostgreSQL row and server receipt time. A final manual Microsoft Edge test of a browser-generated event is awaiting participant execution; a fresh published exam is prepared for that check. The saved/managed ChatGPT in-app browser local-network restriction has not been bypassed. The examples above are illustrative contracts; the counts in this section are actual executions.
