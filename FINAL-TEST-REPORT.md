# Final test report

## Live browser follow-up: 2026-12-15

The user signed in interactively in the built-in browser. Administrator dashboard, user list, question bank, exam list and results loaded. The Administrator created, assigned to Student #3, and published `Live monitoring verification 1747` (exam #13); the originally requested monitoring exam had expired and its activity list was empty.

The Student started attempt #8, saved an answer, returned to the list, resumed and saw the same selection, saved the second answer and submitted. The Examiner saw 2/2 correct and published the result; the Student subsequently saw attempt #8 with 2/2 and 100% under My results.

A real browser context-menu interaction displayed a notice and appeared in the Examiner Activity screen for Student #3. A read-only PostgreSQL query confirmed `ContextMenuOpened`, warning shown, linked to attempt #8, Student #3 and exam #13, received at 2026-12-15 17:48:33.775914 +05:30. Fullscreen exit produced a UI notice, but no matching database row was found; it remains unverified. A tab-switch event was not tested. Automatic submission was not retested in this browser session; prior isolated PostgreSQL test results are described below.

Screenshots of the Examiner Activity screen and Student result were captured and displayed during the session; they were not saved as project files. Complete CRUD, all monitoring event types and all features were not tested in this session.

Recorded 2026-12-15 at 17:11 IST. Candidate branch: `feature/backend-hardening`, commit `f5443fd`.

Follow-up at 17:19 IST: frontend, API liveness and PostgreSQL readiness again returned 200. Direct API login returned the expected Administrator, Examiner and Student roles for all three seeded accounts. These are HTTP checks; no browser interaction or new screenshot was performed. The earlier saved/managed browser security restriction has not been reported as lifted, so the requested browser tests remain unexecuted.

## Checks performed for this report

| Check | Result | Evidence |
|---|---|---|
| Frontend HTTP response | Pass | `http://localhost:5174/` returned 200. This does not establish browser functionality. |
| API liveness | Pass | `http://127.0.0.1:5081/api/health` returned 200. |
| PostgreSQL readiness | Pass | `http://127.0.0.1:5081/api/health/ready` returned 200. |
| Git state before this report | Pass | Feature branch clean and at `f5443fd`. |
| Current Edge role and feature checks | Not executed | A previously enforced local browser access restriction requires user intervention; no alternate browser automation path was used to bypass it. |
| Browser-generated tab switch, fullscreen exit and other monitoring events | Not executed | No current browser event or Examiner Activity row has been observed for the named exam. |
| New screenshots | Not captured | Current browser testing was blocked. Existing screenshots in `screenshots/` are from earlier verification. |

## Earlier recorded evidence

The earlier candidate verification recorded 34/34 unit tests, 12/12 isolated PostgreSQL integration tests, frontend build and lint, and Postman runs of 27 requests/55 assertions and 6 requests/10 assertions. Earlier Edge testing covered all three roles and the core examination/result workflow. These are prior results, not new tests performed for this report. See `PROGRESS.md` and `BACKEND-HANDOFF.md` for scope and limitations.

Monitoring API persistence was verified earlier. A browser-generated event for “Monitoring event verification 20261215-111810” has not been confirmed in the Examiner UI or PostgreSQL. Browser event types are not marked passed without that evidence.

## Outstanding action

Resolve the saved or managed ChatGPT browser access restriction, or manually use Microsoft Edge to sign in and perform the monitoring check. Do not share passwords or tokens. After an event is generated, compare the Examiner Activity entry with its associated attempt and database row.
