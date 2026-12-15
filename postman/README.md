# Postman workflow

The collection builds a disposable local workflow: Administrator login → create Examiner and Student → Examiner creates a subject, questions and exam → assign/publish → Student starts, answers and submits → Examiner reviews activity and publishes the result → Student reads the published result. It also checks an invalid cross-question option, student access denial, anonymous 401 handling, and answer-key confidentiality.

## Import and run

The main workflow collection has 27 requests. The separate [`ExamSphere.requirement-edge-cases.postman_collection.json`](ExamSphere.requirement-edge-cases.postman_collection.json) adds six PDF-specific checks: resubmission after finalization, one-result uniqueness and rejection of a start before the scheduled window. Run it after the main collection using the same local environment.

1. Start PostgreSQL and configure the API's local connection string and JWT signing key using ignored `backend/.env.local` or .NET user secrets/environment variables. Apply the EF migration. Create an active Administrator account manually or use the Development-only seed process in `docs/HOW-TO-RUN.md`.
2. Start the API on `http://localhost:5080`.
3. Import `ExamSphere.postman_collection.json` and `ExamSphere.postman_environment.json` into Postman; select the **ExamSphere local** environment.
4. Set `adminEmail` and `adminPassword` in that local environment. Do not put real credentials or tokens in the checked-in collection/environment files.
5. Run the main collection in request order. Its pre-request scripts create unique local Examiner/Student emails and temporary passwords and schedule the exam as already open with a future end.
6. Review the Postman test results. Requests 18–27 check cross-question option rejection, valid saving, activity, finalization, staff review/publication, student result visibility, role denial and anonymous access.
7. Run the six-request requirement edge-case collection with that same environment.

The collection creates new accounts, subjects, questions, exams, assignments, attempts and results. Use a disposable local/test database. In the current Development database, the primary Newman run passed **27/27 requests and 55/55 assertions**. The separate requirements collection passed **6/6 requests and 10/10 assertions**, including the 409 early-start check. A separate one-minute exam also verified worker-driven automatic finalization. See [`PROGRESS.md`](../PROGRESS.md) and [`REQUIREMENTS-CHECKLIST.md`](../REQUIREMENTS-CHECKLIST.md) for the execution details.

If you export a populated Postman environment after running, it may contain passwords or JWTs. Keep that export local and never commit it.
