# Postman workflow

The collection builds a disposable local workflow: Administrator login → create Examiner and Student → Examiner creates a subject, questions and exam → assign/publish → Student starts, answers and submits → Examiner reviews activity and publishes the result → Student reads the published result. It also checks an invalid cross-question option, student access denial, anonymous 401 handling, and answer-key confidentiality.

## Import and run

1. Start PostgreSQL and configure the API's local connection string and JWT signing key using ignored `backend/.env.local` or .NET user secrets/environment variables. Apply the EF migration. Create an active Administrator account manually or use the Development-only seed process in `docs/HOW-TO-RUN.md`.
2. Start the API on `http://localhost:5080`.
3. Import `ExamSphere.postman_collection.json` and `ExamSphere.postman_environment.json` into Postman; select the **ExamSphere local** environment.
4. Set `adminEmail` and `adminPassword` in that local environment. Do not put real credentials or tokens in the checked-in collection/environment files.
5. Run the collection in request order. The pre-request scripts create unique local Examiner/Student emails and temporary passwords and schedule the exam as already open with a future end.
6. Review the Postman test results. Requests 18–27 check cross-question option rejection, valid saving, activity, finalization, staff review/publication, student result visibility, role denial and anonymous access.

The collection creates new accounts, subjects, questions, exams, assignments, attempts and results. Use a disposable local/test database. It has been JSON-parsed in this workspace but has **not** been executed in Postman because PostgreSQL credentials and an initialized database are unavailable. Its expected assertions are not test evidence until an actual run is recorded in `PROGRESS.md`.

If you export a populated Postman environment after running, it may contain passwords or JWTs. Keep that export local and never commit it.
