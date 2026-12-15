# ExamSphere API documentation

This document describes the existing ASP.NET Core controllers and DTO contracts. It is a route guide, not evidence that database-backed requests have passed. The canonical request/response detail is in [`../API-CONTRACTS.md`](../API-CONTRACTS.md), and the same routes are exposed through Swagger in Development.

## Base URL and authentication

- Local API base: `http://localhost:5080/api`
- Swagger UI in Development: `http://localhost:5080/swagger`
- Full health URL: `GET http://localhost:5080/api/health`.
- Payloads and timestamps use JSON and ISO 8601 UTC values.
- Routes in the tables are relative to the `/api` base path. All routes require `Authorization: Bearer <accessToken>` except `GET /health` and `POST /auth/login`.
- Protected requests validate JWT signature, issuer, audience, expiration, active account status and current database role.
- Use `api/health` to check process liveness and connection-string configuration. `databaseConfigured: true` means a string is configured; it does not mean PostgreSQL connectivity succeeded.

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

## Testing and current verification boundary

The xUnit suite has 34 passing unit tests for business rules, access helpers, DTO confidentiality, seed definitions and local configuration key mapping. Swagger route/anonymous-auth smoke checks have passed. PostgreSQL migration, data CRUD, role logins, transaction/concurrency behavior, seeder execution, Postman collection and browser end-to-end flow are pending local DB credentials and migration application. Record actual outcomes in `PROGRESS.md`; do not treat the example requests or expected Postman assertions as test results.
