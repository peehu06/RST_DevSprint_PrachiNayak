# ExamSphere

ExamSphere is an online examination platform for the RST DevSprint .NET competition. It is intended to help administrators manage accounts and subjects, examiners build and schedule assessments, and students complete assigned exams with server-controlled timing and results.

## Project status

Implementation is in progress. See [progress.md](progress.md) for the current work log and [REQUIREMENTS-CHECKLIST.md](REQUIREMENTS-CHECKLIST.md) for the page-referenced acceptance criteria. Features remain unchecked until verified.

## Planned stack

- React, Vite, JavaScript, Tailwind CSS, Lucide React
- ASP.NET Core Web API on .NET 10
- PostgreSQL with Entity Framework Core and Npgsql
- JWT authentication, Swagger/OpenAPI, and a Postman collection

The official problem statement allows .NET 8 or .NET 10. .NET 10 is selected because it is installed in the development environment and remains supported; .NET 8 support ended on 2026-11-09. See Microsoft's [support dates](https://learn.microsoft.com/lifecycle/products/microsoft-net-and-net-core).

## Requirements and scope

The solution must support role-based administration, subject/question management, scheduled examinations, persisted answers, server-side automatic finalization, result review/publication, browser activity signals, and database-backed dashboards. The official PDF remains the requirements source of truth.

All project work is scoped to this repository. Local credentials and secret configuration must stay out of Git.

## Setup

Setup commands and database configuration will be added after the application scaffold is in place.
