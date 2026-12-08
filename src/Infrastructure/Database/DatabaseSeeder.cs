using Application.Abstractions.Authentication;
using Domain.Employees;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Infrastructure.Database;

public sealed class DatabaseSeeder(
    ApplicationDbContext dbContext,
    IPasswordHasher passwordHasher,
    IDateTimeProvider dateTimeProvider)
{
    public static readonly Guid DemoEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        await dbContext.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS "AuditLogs" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_AuditLogs" PRIMARY KEY,
                "EntityName" TEXT NOT NULL,
                "EntityId" TEXT NOT NULL,
                "Action" TEXT NOT NULL,
                "PerformedBy" TEXT NOT NULL,
                "Details" TEXT NOT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_AuditLogs_EntityName_EntityId" ON "AuditLogs" ("EntityName", "EntityId");
            CREATE TABLE IF NOT EXISTS "Roles" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_Roles" PRIMARY KEY,
                "Name" TEXT NOT NULL,
                "Description" TEXT NOT NULL,
                "PermissionsCsv" TEXT NOT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_Roles_Name" ON "Roles" ("Name");
            CREATE TABLE IF NOT EXISTS "SystemSettings" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_SystemSettings" PRIMARY KEY,
                "CompanyName" TEXT NOT NULL,
                "AutoGenerateEmployeeCode" INTEGER NOT NULL,
                "EmployeeCodePrefix" TEXT NOT NULL,
                "EmployeeCodeNextNumber" INTEGER NOT NULL,
                "EmployeeCodePadding" INTEGER NOT NULL,
                "DefaultCurrency" TEXT NOT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL
            );
            """,
            cancellationToken);

        try
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                """ALTER TABLE "Employees" ADD COLUMN "Code" TEXT NOT NULL DEFAULT '';""",
                cancellationToken);
        }
        catch
        {
            // Column already exists
        }

        DateTime now = dateTimeProvider.UtcNow;

        if (!await dbContext.Employees.AnyAsync(cancellationToken))
        {
            var employees = new[]
            {
                Employee.Create(
                    "Sara Ahmed",
                    "sara.ahmed@interface.com",
                    "Senior Full-Stack Engineer",
                    "Engineering",
                    new DateOnly(2023, 3, 15),
                    18000m,
                    EmployeeStatus.Active,
                    1200m,
                    2500m,
                    300m,
                    now,
                    DemoEmployeeId,
                    "EMP-0001"),
                Employee.Create(
                    "Omar Hassan",
                    "omar.hassan@interface.com",
                    "Backend Architect",
                    "Engineering",
                    new DateOnly(2022, 7, 1),
                    24000m,
                    EmployeeStatus.Active,
                    1500m,
                    3000m,
                    0m,
                    now,
                    code: "EMP-0002"),
                Employee.Create(
                    "Nour El-Din",
                    "nour.eldin@interface.com",
                    "Product Manager",
                    "Product",
                    new DateOnly(2024, 1, 10),
                    14000m,
                    EmployeeStatus.Active,
                    1000m,
                    0m,
                    250m,
                    now,
                    code: "EMP-0003"),
                Employee.Create(
                    "Mona Khaled",
                    "mona.khaled@interface.com",
                    "HR Specialist",
                    "Human Resources",
                    new DateOnly(2023, 9, 5),
                    9500m,
                    EmployeeStatus.Active,
                    0m,
                    0m,
                    0m,
                    now,
                    code: "EMP-0004"),
                Employee.Create(
                    "Karim Mostafa",
                    "karim.mostafa@interface.com",
                    "Financial Analyst",
                    "Finance",
                    new DateOnly(2024, 5, 20),
                    12000m,
                    EmployeeStatus.Active,
                    800m,
                    1500m,
                    150m,
                    now,
                    code: "EMP-0005"),
                Employee.Create(
                    "Youssef Tarek",
                    "youssef.tarek@interface.com",
                    "QA Automation Engineer",
                    "Engineering",
                    new DateOnly(2021, 11, 12),
                    11000m,
                    EmployeeStatus.Inactive,
                    500m,
                    1000m,
                    0m,
                    now,
                    code: "EMP-0006")
            };

            await dbContext.Employees.AddRangeAsync(employees, cancellationToken);
        }

        if (!await dbContext.Users.AnyAsync(cancellationToken))
        {
            var users = new[]
            {
                User.Create(
                    "hr@interface.com",
                    "HR Administrator",
                    passwordHasher.Hash("Hr@123456"),
                    UserRoles.HR,
                    now),
                User.Create(
                    "sara.ahmed@interface.com",
                    "Sara Ahmed",
                    passwordHasher.Hash("Emp@123456"),
                    UserRoles.Employee,
                    now,
                    DemoEmployeeId)
            };

            await dbContext.Users.AddRangeAsync(users, cancellationToken);
        }

        if (!await dbContext.Roles.AnyAsync(cancellationToken))
        {
            var roles = new[]
            {
                Role.Create(
                    UserRoles.HR,
                    "Full HR & Payroll administration access across employees, payslips, users, roles, and audit logs.",
                    Permissions.All,
                    now),
                Role.Create(
                    UserRoles.Employee,
                    "Self-service employee access restricted to viewing own profile and monthly payslip.",
                    [Permissions.PayrollRead],
                    now)
            };

            await dbContext.Roles.AddRangeAsync(roles, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // Backfill missing employee codes for existing databases
        var missingCodes = await dbContext.Employees
            .Where(e => string.IsNullOrEmpty(e.Code))
            .OrderBy(e => e.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        if (missingCodes.Count > 0)
        {
            int seq = 1;
            foreach (var emp in missingCodes)
            {
                emp.Update(
                    emp.FullName,
                    emp.Email,
                    emp.JobTitle,
                    emp.Department,
                    emp.HireDate,
                    emp.BaseMonthlySalary,
                    emp.Status,
                    emp.TransportAllowance,
                    emp.HousingAllowance,
                    emp.OtherDeductions,
                    now,
                    $"EMP-{seq:D4}");
                seq++;
            }
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!await dbContext.SystemSettings.AnyAsync(cancellationToken))
        {
            int count = await dbContext.Employees.CountAsync(cancellationToken);
            await dbContext.SystemSettings.AddAsync(
                Domain.Settings.SystemSetting.CreateDefault(count + 1, now),
                cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!await dbContext.AuditLogs.AnyAsync(cancellationToken))
        {
            var existingEmployees = await dbContext.Employees.AsNoTracking().ToListAsync(cancellationToken);
            var seedLogs = existingEmployees.Select(emp =>
                Domain.Audit.AuditLog.Create(
                    nameof(Employee),
                    emp.Id,
                    "Created",
                    "hr@interface.com",
                    $"Initial employee record created for '{emp.FullName}' ({emp.JobTitle}, {emp.Department}) with base salary {emp.BaseMonthlySalary:F2}.",
                    emp.CreatedAtUtc)).ToList();

            await dbContext.AuditLogs.AddRangeAsync(seedLogs, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
