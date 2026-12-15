# API Contracts

This file defines the JSON contract before role-based feature endpoints are implemented. Base path is `/api`; requests and responses use `application/json`. All timestamps are ISO 8601 UTC strings ending in `Z`. IDs are positive integers. `Authorization: Bearer <accessToken>` is required except for health and login.

## Common rules

- Authentication: JWT bearer token with validated signature, issuer, audience, and expiry. Disabled accounts are rejected on protected requests.
- Authorization: route roles are checked on the server. Examiners can access only records they own; students can access only their assigned exams, attempts, and published results. Administrators can view/manage all exams, users, subjects, questions, assignments, monitoring, and results.
- Request validation errors, missing resources, conflicts, rate limits, and internal errors use RFC 9457/7807 `ProblemDetails`; internal stack traces and secrets are never returned.
- Standard error body:

```json
{
  "type": "about:blank",
  "title": "Request could not be completed",
  "status": 400,
  "detail": "A concise safe explanation",
  "instance": "/api/resource",
  "traceId": "00-..."
}
```

- Configured limits: login 5 requests/minute/IP; activity events 60 requests/minute/user-and-attempt. Return `429 Too Many Requests` with `Retry-After` when limited.
- Exam questions, options, marks and answer keys become immutable when published or once an attempt exists. Student DTOs never contain `isCorrect`, answer keys, or scoring metadata.

## Health and authentication

| Method and path | Roles | Request | Response |
|---|---|---|---|
| `GET /health` | Public | None | `service`, `status`, `databaseConfigured` |
| `GET /health/ready` | Public | None | `service`, `status`, `database`; executes PostgreSQL `SELECT 1`, returning Problem Details `503` if the database is unavailable |
| `POST /auth/login` | Public; rate limited | `LoginRequest` | `AuthResponse` |
| `GET /auth/me` | Any active user | None | `CurrentUserResponse` |

`LoginRequest`: `{ "email": "student@example.test", "password": "local-password" }`.

`AuthResponse`: `{ "accessToken": "...", "tokenType": "Bearer", "expiresAtUtc": "...Z", "user": { "id": 7, "fullName": "Student One", "email": "student@example.test", "role": "Student" } }`.

## Users, subjects and questions

| Method and path | Roles | Request | Response |
|---|---|---|---|
| `GET /users?role=&search=` | Administrator | Query filters | `UserSummary[]` |
| `POST /users` | Administrator | `CreateUserRequest` | `UserSummary` (201); password is never returned |
| `GET /users/{userId}` | Administrator | None | `UserSummary` |
| `PUT /users/{userId}` | Administrator | `UpdateUserRequest` | `UserSummary` |
| `POST /users/{userId}/deactivate` | Administrator | None | 204 |
| `POST /users/{userId}/activate` | Administrator | None | 204 |
| `GET /subjects` | Administrator; Examiner (owned only) | None | `SubjectResponse[]` |
| `POST /subjects` | Administrator; Examiner | `SubjectRequest` | `SubjectResponse` (201) |
| `GET /subjects/{subjectId}` | Administrator; owning Examiner | None | `SubjectResponse` |
| `PUT /subjects/{subjectId}` | Administrator; owning Examiner | `SubjectRequest` | `SubjectResponse` |
| `DELETE /subjects/{subjectId}` | Administrator; owning Examiner | None | 204 (soft deactivate) |
| `GET /questions?subjectId=&difficulty=&search=` | Administrator; Examiner (owned subjects only) | Query filters | `QuestionStaffResponse[]` |
| `POST /questions` | Administrator; Examiner (owned subject only) | `QuestionRequest` | `QuestionStaffResponse` (201) |
| `GET /questions/{questionId}` | Administrator; owning Examiner | None | `QuestionStaffResponse` |
| `PUT /questions/{questionId}` | Administrator; owning Examiner | `QuestionRequest` | `QuestionStaffResponse` |
| `DELETE /questions/{questionId}` | Administrator; owning Examiner | None | 204 (archive; conflict if locked/in use) |

`CreateUserRequest`: `{ "fullName": "Student One", "email": "student@example.test", "password": "local-password", "role": "Student" }`. The password is hashed with ASP.NET Core `PasswordHasher<User>`. Only an Administrator can set roles; public registration is not provided.

`SubjectRequest`: `{ "name": "Mathematics", "description": "Algebra and geometry" }`.

`QuestionRequest`: `{ "subjectId": 2, "text": "...", "marks": 2, "difficulty": "Easy", "options": [{ "text": "A", "isCorrect": false }, { "text": "B", "isCorrect": true }, { "text": "C", "isCorrect": false }, { "text": "D", "isCorrect": false }] }`. Exactly four options and one correct option are required. `QuestionStaffResponse` can include correctness because only authorized staff routes return it.

## Examinations and assignments

| Method and path | Roles | Request | Response |
|---|---|---|---|
| `GET /exams` | Administrator (all); Examiner (owned) | Optional `isPublished` | `ExamStaffResponse[]` |
| `POST /exams` | Administrator; Examiner | `ExamRequest` | `ExamStaffResponse` (201) |
| `GET /exams/{examId}` | Administrator; owning Examiner | None | `ExamStaffResponse` |
| `PUT /exams/{examId}` | Administrator; owning Examiner | `ExamRequest` | `ExamStaffResponse` |
| `POST /exams/{examId}/publish` | Administrator; owning Examiner | None | `ExamStaffResponse` |
| `POST /exams/{examId}/unpublish` | Administrator; owning Examiner | None | `ExamStaffResponse` |
| `PUT /exams/{examId}/assignments` | Administrator; owning Examiner | `{ "studentIds": [7, 8] }` | `AssignmentResponse[]` |
| `GET /exams/{examId}/assignments` | Administrator; owning Examiner | None | `AssignmentResponse[]` |

`ExamRequest`: `{ "title": "Midterm", "description": "...", "instructions": "...", "subjectId": 2, "questionIds": [10, 11], "passingMarks": 5, "startsAtUtc": "2026-12-16T04:30:00Z", "endsAtUtc": "2026-12-16T05:30:00Z", "durationMinutes": 45 }`. Timestamps are ISO-8601 UTC instants. Total marks are calculated from selected, active questions in the selected subject; client totals are never accepted. Question IDs must be unique. End must be later than start and passing marks must be between zero and the calculated total. An Examiner may manage exams only for subjects they own; an Administrator can manage every subject's exams.

`ExamStaffResponse` includes exam identity/text, subject and creator IDs, calculated total and passing marks, UTC schedule, optional duration, publication timestamps, ordered question summaries (`questionId`, `text`, `marks`, `sortOrder`), and active assignment count. It does not expose student answers or results.

`AssignmentRequest`: `{ "studentIds": [7, 8] }`. Every ID must refer to an active Student; duplicates or any invalid ID reject the whole update. `AssignmentResponse` contains assignment/exam/student IDs, student name/email, active flag, and assignment UTC time.

Exams are editable while drafts and before any attempt. First publication requires at least one question and one active assignment. Once an exam has been published or an attempt exists, its questions, options, marks, schedule, and assignments are locked. Unpublishing is allowed only when no attempt exists; it does not make an already published exam editable. Starting an attempt uses server UTC time and persists its deadline as the earlier of scheduled end and start plus individual duration; without a duration the scheduled end is the deadline.

## Student attempt and answer flow

| Method and path | Roles | Request | Response |
|---|---|---|---|
| `GET /student/exams` | Student | None | `StudentExamSummary[]` |
| `POST /exams/{examId}/attempts/start` | Assigned Student | None | Existing active `StudentAttemptResponse` (200) or new one (201) |
| `GET /attempts/{attemptId}` | Owning Student; authorized staff read-only | None | `StudentAttemptResponse` |
| `PUT /attempts/{attemptId}/answers/{questionId}` | Owning Student | `{ "selectedOptionId": 44 }` or `{ "selectedOptionId": null }` to clear | `SavedAnswerResponse` |
| `POST /attempts/{attemptId}/submit` | Owning Student | `{}` | `SubmissionReceipt` |
| `GET /attempts/{attemptId}/result` | Owning Student (published only); authorized staff | None | `ResultResponse` |

`StudentExamSummary`: exam ID/title/subject, schedule, optional duration, question count/total marks, and the student's attempt ID/status/deadline if one exists. Only published exams with an active assignment are listed.

`StudentAttemptResponse`: attempt/exam/student IDs, exam title/instructions, server UTC time, persisted deadline, status, and ordered questions with text/options `{ id, text, sortOrder }` only plus the student's saved option IDs. It must not include correct answer IDs, `isCorrect` flags, or any other answer-key metadata. A retry after page refresh returns the same active attempt; finalized attempts cannot reopen.

`SavedAnswerResponse`: `{ "questionId": 10, "selectedOptionId": 44, "savedAtUtc": "...Z" }`. The backend verifies the question belongs to the attempt's exam, the selected option belongs to that exact question, and server time is before the persisted deadline.

`SubmissionReceipt`: `{ "attemptId": 9, "status": "Submitted", "submissionMode": "Manual", "submittedAtUtc": "...Z", "resultPublished": false }`. If a submit request arrives at or after the persisted deadline, it finalizes automatically using the deadline as the effective submission time. Scores remain hidden from students until an authorized Examiner or Administrator publishes the result.

`ResultResponse` includes attempt/exam/student IDs and names, total/obtained marks, percentage, correct/incorrect/unanswered counts, pass status, publication status, submission time/mode, and calculation time. It never contains selected or correct option IDs. Students receive it only after publication; authorized staff can review and publish it.

## Results, monitoring and dashboards

| Method and path | Roles | Request | Response |
|---|---|---|---|
| `GET /results` | Administrator (all); Examiner (owned exams); Student (own published only) | None | Role-scoped `ResultResponse[]` |
| `POST /results/{resultId}/publish` | Administrator; owning Examiner | None | `ResultResponse` |
| `GET /exams/{examId}/activity` | Administrator; owning Examiner | Optional `studentId` | `ActivityLogResponse[]` |
| `POST /attempts/{attemptId}/activity` | Owning active Student; rate limited | `{ "eventType": "TabHidden", "warningShown": true }` | 201 `ActivityLogResponse` |
| `GET /dashboards/admin` | Administrator | None | `AdminDashboardResponse` |
| `GET /dashboards/examiner` | Examiner | None | `ExaminerDashboardResponse` |
| `GET /dashboards/student` | Student | None | `StudentDashboardResponse` |

`ActivityLogResponse`: `{ "id": 22, "examId": 4, "attemptId": 9, "studentId": 7, "studentFullName": "Student One", "eventType": "TabHidden", "receivedAtUtc": "...Z", "warningShown": true }`. The client does not send a timestamp; the API uses its `TimeProvider` clock. The endpoint accepts only the owner of an active attempt before its deadline and applies the `monitoring` rate-limit policy.

Dashboard DTOs contain counts from the authenticated role's authorized database scope: administrators see total/active users by role, subjects, questions, exams, active attempts and unpublished results; examiners see owned-subject/exam/question counts, active attempts and unpublished results; students see their assigned/upcoming exams, active/completed attempts and published results. No placeholder or sample metrics are returned.

Activity `eventType` is one of `TabHidden`, `WindowBlurred`, `FullscreenExited`, `CopyAttempted`, `PasteAttempted`, or `ContextMenuOpened`. Server receipt time is authoritative. These events are review signals, not proof of misconduct.

## Timing and concurrency guarantees

- `TimeProvider` supplies server UTC time to all exam eligibility, answer, submission and background finalization services.
- A persisted deadline is `min(EndsAtUtc, StartedAtUtc + DurationMinutes)` when duration exists; otherwise it is `EndsAtUtc`.
- Manual submission and the background finalizer use the same transactional, idempotent service. The unique attempt/result constraints are the final duplicate-prevention layer.
- Answer saves, manual submission and background finalization lock the attempt row in PostgreSQL, serialize competing requests, and commit attempt status/results atomically. An answer at or after the persisted deadline triggers finalization and receives a conflict response even when the worker has not run yet.
- The background worker scans overdue active attempts immediately at startup, then repeats on a short interval; overdue attempts are therefore recovered after restart without an open browser.
- The contract and DTO names here are the source for controller signatures, Swagger/OpenAPI, frontend service calls and Postman requests. Update this file when a contract changes.
