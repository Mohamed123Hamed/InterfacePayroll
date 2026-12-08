# AI Session Log

## Prompt 1 — Assessment Breakdown
> Shared the Interface 2026 Full-Stack Code Assessment email & 5-page PDF and asked for a structured breakdown of requirements, evaluation criteria, and deliverables.

## Prompt 2 — Implementation Request
> Requested scaffolding the project with:
> - Backend: **.NET 10** Web API using Clean Architecture (`SharedKernel`, `Domain`, `Application`, `Infrastructure`, `Web.Api`).
> - Frontend: **Angular 20** + **Bootstrap 5** + custom **SCSS**.
> - Complete implementation of Employee CRUD, progressive Payroll Calculation, RFC 7807 error handling, JWT RBAC, Unit Tests, Docker, CI, and documentation.

## Prompt 3 — Verification & Integration Tests
> Verified zero-warning Angular 20 production build and added ASP.NET Core `WebApplicationFactory` API integration tests covering `/health`, JWT auth, RBAC (`401`/`403`), RFC 7807 validation (`400`/`409`/`422`), and payslip calculation end-to-end.

## Tooling & Configuration
- **Assistant:** Antigravity (Google DeepMind)
- **Custom skills / MCP servers used:** None
- **Human review:** Reviewed architecture, ran all 33 automated tests (`dotnet test`), and ran the full stack locally to verify UI & API flows.
