# AI Usage Transparency

Per Section 6 of the Interface Full-Stack Code Assessment, this folder documents AI assistance used during development.

## Tools Used
- **Antigravity (Google DeepMind coding assistant)** — used to scaffold the Clean Architecture .NET 10 backend, xUnit unit & integration test suites, Angular 20 + Bootstrap 5 frontend, and CI workflows.

## Parts Assisted by AI
- Clean Architecture + CQRS project scaffolding (`SharedKernel`, `Domain`, `Application`, `Infrastructure`, `Web.Api`, `UnitTests`, `IntegrationTests`)
- Progressive tax & social insurance calculation engine (OCP strategies) and edge-case tests
- Angular 20 standalone lazy-loaded components, reactive forms, interceptors, and Bootstrap 5 Dark/Light templates
- GitHub Actions CI and documentation

## Verification & Ownership
- Every file was reviewed, built, and verified locally (`dotnet test` — **42/42 tests passing**; `ng build` — **0 errors / 0 warnings**).
- See [session-log.md](./session-log.md) for the prompt & session summary.
