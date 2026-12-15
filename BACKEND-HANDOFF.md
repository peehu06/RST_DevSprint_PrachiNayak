# Backend hardening handoff

**Date:** 2026-12-15
**Branch:** `feature/backend-hardening`
**Stable baseline:** `main` at `88a1979`
**Final review commit:** `d28e3e3`
**Scope:** Required verification and small backend improvements only. No merge to `main` has been made.

## Completed

- Added public `GET /api/health/ready`. It executes PostgreSQL `SELECT 1`, returns `200` with `status=ready` when PostgreSQL responds, and returns safe Problem Details `503` when it cannot connect. The existing `/api/health` contract remains intact.
- Added structured logs for examination starts, answer saves, submission responses and automatic finalization. Logs use IDs and operation state, not answer contents or credentials.
- Changed the examination start query to EF Core `AsSplitQuery` after the real PostgreSQL run surfaced EF's multiple-collection join warning. This asks EF to load the nested question/option collections with separate queries instead of creating one large joined result.
- Reviewed the existing attempt/answer/result indexes and constraints. The overdue scan already has a `(Status, DeadlineAtUtc)` index, and unique keys already prevent duplicate attempts, answers and results. No extra index or constraint was justified, so no migration was added.
- Added an isolated PostgreSQL integration project. It enforces the database name `examsphere_backend_hardening_test` before migrations or table resets. No integration test connected to, reset or dropped `examsphere_db`.
- Integration-test user passwords are generated randomly when the test process starts, rather than stored as a fixed source constant.
- Updated API route documentation, progress evidence and this handoff. No migration or database schema change was needed.

## Defects and review findings

- No confirmed application correctness defect was exposed by the backend verification suite.
- Fixed two defects in the new test harness: authenticated clients now use the `WebApplicationFactory` handler, and the restart-recovery outage pause uses milliseconds rather than accidentally waiting 2,300 seconds.
- The EF multiple-collection warning was a query-efficiency finding; the split-query change addresses it.

## Actual verification results

- Existing unit suite: **34/34 passed**.
- PostgreSQL integration suite: **12/12 passed** against a separate PostgreSQL 19 cluster and `examsphere_backend_hardening_test` database.
- The final integration test project build completed with **0 errors** and **32 non-blocking xUnit1051 cancellation-token analyzer warnings**. The application API build/publish completed with **0 errors**.
- API build/publish: **0 errors**. No migration was added or changed.
- Readiness: actual PostgreSQL query returned `200`; a connection to an unavailable port returned `503`. The existing liveness route still returned `200` with its original fields.
- Final candidate smoke run against PostgreSQL 17 `examsphere_db` (no reset, seeding disabled): liveness `200`, readiness `200`, Swagger JSON `200`, and Administrator/Examiner/Student logins all succeeded. Frontend build and lint passed.
- Final Newman rerun against the candidate API: main collection **27/27 requests, 55/55 assertions**; requirements edge cases **6/6 requests, 10/10 assertions**; zero failures in either final run. A first rerun hit the configured login rate limit; the clean rerun passed after the limit window cleared.
- The final secret scan found no production credentials, JWTs, private keys, local environment files or database dumps in the current worktree. It identified one synthetic integration-test password in the earlier specialist commit history. The current source generates test passwords at runtime; removing the historical value would require rewriting a preserved commit, which this assignment forbids.
- Concurrency: 12 simultaneous starts created one attempt; concurrent answer writes kept one answer row; 10 simultaneous submissions created one result; manual submission racing the overdue finalizer persisted one result.
- Deadline and recovery: an answer blocked on the attempt row until after its deadline returned `409`, saved no answer and caused one automatic result. An overdue attempt remained active while the API was stopped and was automatically finalized after the API restarted.
- Security: cross-student attempt reads, cross-examiner attempt reads and non-owner activity reads were denied; a previously issued JWT was rejected after account deactivation; the student attempt response contained no correct-answer fields.
- Monitoring: API-level activity persistence and server receipt time passed in integration tests and Newman. A final manual Microsoft Edge browser-generated event check is awaiting participant execution; a fresh published exam was prepared. The saved/managed ChatGPT in-app browser restriction was not bypassed.

## Changed files

- `backend/Program.cs`
- `backend/Services/ExamAttemptService.cs`
- `tests/ExamSphere.Api.IntegrationTests/`
- `API-CONTRACTS.md`
- `README.md`
- `docs/API-DOCUMENTATION.md`
- `JUDGE-PREPARATION.md`
- `PROGRESS.md`
- `REQUIREMENTS-CHECKLIST.md`
- `BACKEND-HANDOFF.md`

## API and migration changes

- Added anonymous `GET /api/health/ready`, with `200`/`503` results described above.
- No frontend route changed. The old `/api/health` response is unchanged.
- No EF migration or schema update was required.

## Integration instructions

1. Provision a disposable PostgreSQL database named exactly `examsphere_backend_hardening_test` on an isolated local or CI PostgreSQL instance. Do not point these tests at `examsphere_db` or any database with data to preserve. Each test resets tables in the dedicated test database.
2. Set `EXAMSPHERE_TEST_CONNECTION` to the application-role connection string for that database. Set `EXAMSPHERE_TEST_ADMIN_CONNECTION` to a connection string for the same database whose role can inspect `pg_stat_activity` for lock-wait assertions. Keep both values in the local process environment or a secret store.
3. Restore and run from the repository root:

   ```powershell
   dotnet restore tests/ExamSphere.Api.IntegrationTests/ExamSphere.Api.IntegrationTests.csproj
   dotnet test --project tests/ExamSphere.Api.IntegrationTests/ExamSphere.Api.IntegrationTests.csproj
   ```

4. Run the existing unit suite:

   ```powershell
   dotnet test --project tests/ExamSphere.Api.Tests/ExamSphere.Api.Tests.csproj
   ```

The test factory refuses a connection whose database name is not the dedicated test name. The test app disables the Development demo seeder and seeds only its own fixed test scenario.

## Git and remaining limits

- Stable baseline: `88a1979` on `main`.
- Hardening implementation: `bce2c08` (`feat: harden PostgreSQL examination operations`).
- Specialist handoff commit: `c7a5bc0` (`docs: finalize backend hardening handoff`). Final review/evidence commit: `d28e3e3`. Both specialist commits remain intact on the candidate branch.
- Final fetch confirmed `origin/main` at `88a1979` and `origin/feature/backend-hardening` at `d28e3e3`, three commits ahead and zero behind. The feature branch is pushed for participant review. No merge or push to `main` was made.
- Remaining verification: participant execution and direct PostgreSQL confirmation of the fresh manual Edge event, plus the official problem-statement release timestamp needed to compare the 24-hour rule.
- SignalR, heartbeat presence and administrative audit trail were not added; they remain optional work outside this hardening scope.
