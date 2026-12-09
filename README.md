# Interface — Employee Management & Payroll API (.NET 10)

Backend Web API for the **Interface 2026 Full-Stack Code Assessment**.

> **Frontend Repository (Angular 20 + Bootstrap 5):** https://github.com/Mohamed123Hamed/InterfacePayroll-admin

## Tech Stack
- **Framework:** ASP.NET Core Web API (**.NET 10**)
- **Architecture:** Clean Architecture + **CQRS** (`ICommandHandler`, `IQueryHandler`, `ValidationDecorator`, `LoggingDecorator` via `Scrutor`) + Audit Trail
- **Database:** SQLite via **Entity Framework Core 10** (auto-created and seeded on startup)
- **Validation & Errors:** **FluentValidation** (automatic decorator pipeline) + **RFC 7807 Problem Details** + global `IExceptionHandler`
- **Authentication & Authorization:** **JWT Bearer** with server-side RBAC (`HR` and `Employee` roles)
- **Observability & Docs:** **Serilog** structured logging, **Swagger / OpenAPI**, and `/health` endpoint
- **Testing:** **xUnit** — 32 isolated unit & architecture boundary tests + 13 API integration tests (`WebApplicationFactory`)

---

## Quick Start

### 1. Run the API (`http://localhost:5000`)
```bash
dotnet run --project src/Web.Api
```
- **Swagger UI:** `http://localhost:5000/swagger`
- **Health Check:** `http://localhost:5000/health`

### 2. Run All Tests (45 tests)
```bash
dotnet test
```

### 3. Configuration
See [`.env.example`](./.env.example) for environment variable overrides (JWT secret, connection string, CORS). No production secrets are committed.

---

## Seeded Demo Accounts & Data
On startup, `DatabaseSeeder` idempotently seeds **24 employees** (`EMP-0001`–`EMP-0024`) across 6 departments (covering all tax brackets, active/inactive states, and zero allowances), **4 roles**, **6 system users**, **System Settings**, and **Audit Logs**:

| Role | Email | Password | Permissions |
|---|---|---|---|
| **HR** | `hr@interface.com` | `Hr@123456` | Full CRUD on employees + view any payslip |
| **Employee** | `sara.ahmed@interface.com` | `Emp@123456` | View own profile and own payslip only (enforced server-side) |

---

## Architecture Overview

```text
├── src/
│   ├── SharedKernel/     # Result<T>, Error, ValidationError, Entity, PagedResult, IDateTimeProvider
│   ├── Domain/           # Employee, User, Money, PayrollConfiguration, Payslip, PayrollCalculator
│   ├── Application/      # CQRS Commands/Queries, Handlers, FluentValidation Validators, Decorators, DTOs, Interfaces
│   ├── Infrastructure/   # EF Core SQLite DbContext, Generic/Specific Repositories, Seeder, JWT, PBKDF2 Hasher, Options
│   └── Web.Api/          # Ultra-Thin Controllers, Composition Root (DI/Pipeline), GlobalExceptionHandler, RFC 7807 CustomResults, Swagger
└── tests/
    ├── UnitTests/        # 32 isolated unit & Clean Architecture boundary tests (PayrollCalculator, Validators, Handlers & RBAC)
    └── IntegrationTests/ # 13 API integration tests (WebApplicationFactory + in-memory SQLite)
```

### Key Architectural Decisions
1. **Clean Architecture & SOLID:** Business rules (`PayrollCalculator`, `Employee`) live in `Domain` with zero dependency on EF Core, HTTP, or ASP.NET Core. Controllers contain no business logic and no `try/catch` blocks.
2. **Result Pattern + RFC 7807 Problem Details:** Domain/validation/auth failures return typed `Result` objects mapped centrally in `CustomResults.Problem(...)` to consistent HTTP status codes (`400`, `401`, `403`, `404`, `409`, `422`). Unexpected exceptions are handled by `GlobalExceptionHandler` (`500`).
3. **Money & Rounding:** All monetary fields use C# `decimal` (base-10) persisted with `precision(18, 2)` to avoid IEEE-754 floating-point drift. Every monetary calculation is rounded via `Money.Round` using **`MidpointRounding.AwayFromZero` to 2 decimal places** (standard commercial half-up rounding).
4. **Configuration-Driven Payroll:** Tax brackets, social insurance rate, and optional cap are bound from `appsettings.json` (`Payroll` section) via `IOptions<PayrollOptions>`.
5. **Library Justification:**
   - `FluentValidation`: Declarative, isolated, testable validation rules.
   - `EntityFrameworkCore.Sqlite`: Real relational database requiring zero external server setup for reviewers.
   - `Serilog.AspNetCore`: Structured request & error logging.
   - `Swashbuckle.AspNetCore`: Interactive OpenAPI documentation with Bearer JWT support.

---

## Payroll Assumptions
- **Gross** = `BaseMonthlySalary + TransportAllowance + HousingAllowance`.
- **Progressive Income Tax** applied to `Gross` across configured brackets:
  - `0 – 5,000`: `0%`
  - `5,000 – 15,000`: `10%`
  - `> 15,000`: `20%`
- **Social Insurance** = `11%` of `BaseMonthlySalary`, capped at `1,500.00` (configurable; `null` disables cap).
- **Net** = `Gross - IncomeTax - SocialInsurance - OtherDeductions`.
- **Inactive Employees:** Payslip generation is explicitly rejected with `422 Unprocessable Entity` (`Employee.Inactive`).
- **Negative Net Guard:** If deductions exceed gross salary, payslip generation fails with `422` (`Payroll.NetSalaryNegative`).

---

## Known Limitations & Next Steps
- Add EF Core migrations and PostgreSQL/SQL Server provider option for production multi-instance deployments.
- Persist monthly payroll run snapshots with server-side PDF export.
- Add refresh tokens / OpenID Connect SSO integration.
- Expand with Leave, Attendance, and Overtime/Bonus modules using the same modular pattern.
