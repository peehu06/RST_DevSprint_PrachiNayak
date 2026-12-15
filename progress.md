# Progress

**Workspace:** `D:\project`  
**Last updated:** 2026-12-15 (Asia/Kolkata)

## Scope boundary

- All project reads, writes, and commands for this task are restricted to `D:\project`.
- Do not inspect or modify files outside this folder, other projects, databases, or external repositories.
- Keep future progress notes in this file.

## Initial inspection

- Folder contents at start: `prompt 2.txt`, `promt 1.txt`, and `RST_DevSprint_Problem_Statement.pdf`.
- No `progress.md` or `AGENTS.md` was present at the folder root.
- Read both prompt files and extracted the PDF text. The PDF reports 15 pages; page 15 had no extractable text, and pages 1–14 were readable.
- No implementation, environment inspection, Git operation, build, or test has been started.

## Project direction recorded from the files

- Project: ExamSphere, an online examination and browser-activity monitoring system for RST DevSprint.
- Prompt-specific stack: React + Vite + JavaScript, Tailwind CSS, Lucide React, ASP.NET Core Web API on .NET 8, PostgreSQL, EF Core/Npgsql, JWT, Swagger/OpenAPI, Postman, Git/GitHub.
- Official PDF permits .NET 8 or .NET 10, PostgreSQL or SQL Server, and React, Angular, or ASP.NET MVC; the supplied prompts narrow the intended choices as listed above.
- Core requirements include role-based authentication, user/subject/question management, scheduled exams and assignments, persisted answers, server-side automatic finalization, evaluation/results, browser activity logs, dashboards, API documentation/testing, and setup/architecture documentation.
- The supplied prompts also require a page-referenced requirements checklist before development, at least five genuine commits, a public individual repository named `RST_DevSprint_PrachiNayak`, and organizer collaborator `ricrbhopal`.
- Secrets and real credentials must not be committed. Browser activity is best-effort evidence, not proof of misconduct.

## Status

- [x] Inspect folder root and inventory files.
- [x] Read supplied prompts and official problem statement.
- [x] Establish folder-only scope and progress tracking.
- [ ] Create `REQUIREMENTS-CHECKLIST.md` with PDF page references before implementation.
- [ ] Begin any development only within `D:\project` and track each milestone here.

## Development started — 2026-12-15

### Environment and repository findings

- `D:\project` did not contain a Git repository; the GitHub CLI is authenticated as `peehu06`.
- The intended public repository already exists: `https://github.com/peehu06/RST_DevSprint_PrachiNayak`.
- Installed: .NET SDK 10.0.100/runtime 10.0.x, Node 26.13.1, npm 11.20.0, Git 2.55.0, GitHub CLI 2.106.1, PostgreSQL client 19.
- PostgreSQL 17 and 19 Windows services are running; `localhost:5432` accepts connections. Passwordless connections as the current Windows user and PostgreSQL superuser both fail, so database creation/migration awaits credentials.
- .NET 8 SDK/runtime is not installed. The official PDF (p. 6) permits .NET 8 or .NET 10. Microsoft lists .NET 8 support ending 2026-11-09; using installed, supported .NET 10 keeps the implementation on the official stack and avoids installing an unsupported runtime. Source: https://learn.microsoft.com/lifecycle/products/microsoft-net-and-net-core
- Requirements extracted into `REQUIREMENTS-CHECKLIST.md`; all implementation items remain unchecked until verified.

### Milestones

- [x] Read project instructions and problem statement; set the project scope boundary.
- [x] Check local environment and confirm intended public repository.
- [x] Create page-referenced requirements checklist.
- [ ] Commit 1: requirements and project setup documentation.
- [ ] Commit 2: backend/frontend scaffold and PostgreSQL configuration.
- [ ] Commit 3: authentication, roles, and user/subject/question APIs.
- [ ] Commit 4: exam scheduling, assignments, answers, and automatic finalization.
- [ ] Commit 5: student workflow, results, monitoring, and dashboards.
- [ ] Commit 6: documentation, Postman collection, and final verification.

### Current blockers

- PostgreSQL server is reachable but requires a database login. Keep credentials local and out of Git; request them only when database setup is ready.

### Repository status

- GitHub remote: `peehu06/RST_DevSprint_PrachiNayak` (public, empty before this work).
- Organizer collaborator check: `ricrbhopal` is not listed; remind participant to invite via repository settings.
- User-provided prompt and PDF files stay in the local workspace and are excluded from the public application repository.
- Framework selection: .NET 10, permitted by PDF p. 6 and supported by the installed SDK/runtime; .NET 8 support ended 2026-11-09.
