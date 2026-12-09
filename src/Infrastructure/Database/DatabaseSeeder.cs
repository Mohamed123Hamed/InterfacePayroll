using Application.Abstractions.Authentication;
using Domain.Audit;
using Domain.Employees;
using Domain.Settings;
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

        var connection = dbContext.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        bool hasCodeColumn = false;
        await using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = """SELECT COUNT(*) FROM pragma_table_info('Employees') WHERE name = 'Code';""";
            object? scalar = await cmd.ExecuteScalarAsync(cancellationToken);
            hasCodeColumn = Convert.ToInt64(scalar) > 0;
        }

        if (!hasCodeColumn)
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                """ALTER TABLE "Employees" ADD COLUMN "Code" TEXT NOT NULL DEFAULT '';""",
                cancellationToken);
        }

        DateTime now = dateTimeProvider.UtcNow;

        var seedEmployees = new[]
        {
            Employee.Create("Sara Ahmed", "sara.ahmed@interface.com", "Senior Full-Stack Engineer", "Engineering", new DateOnly(2023, 3, 15), 18000m, EmployeeStatus.Active, 1200m, 2500m, 300m, now.AddDays(-60), DemoEmployeeId, "EMP-0001"),
            Employee.Create("Omar Hassan", "omar.hassan@interface.com", "Backend Architect", "Engineering", new DateOnly(2022, 7, 1), 24000m, EmployeeStatus.Active, 1500m, 3000m, 0m, now.AddDays(-58), code: "EMP-0002"),
            Employee.Create("Nour El-Din", "nour.eldin@interface.com", "Product Manager", "Product", new DateOnly(2024, 1, 10), 14000m, EmployeeStatus.Active, 1000m, 0m, 250m, now.AddDays(-55), code: "EMP-0003"),
            Employee.Create("Mona Khaled", "mona.khaled@interface.com", "HR Specialist", "Human Resources", new DateOnly(2023, 9, 5), 9500m, EmployeeStatus.Active, 0m, 0m, 0m, now.AddDays(-52), code: "EMP-0004"),
            Employee.Create("Karim Mostafa", "karim.mostafa@interface.com", "Financial Analyst", "Finance", new DateOnly(2024, 5, 20), 12000m, EmployeeStatus.Active, 800m, 1500m, 150m, now.AddDays(-50), code: "EMP-0005"),
            Employee.Create("Youssef Tarek", "youssef.tarek@interface.com", "QA Automation Engineer", "Engineering", new DateOnly(2021, 11, 12), 11000m, EmployeeStatus.Inactive, 500m, 1000m, 0m, now.AddDays(-48), code: "EMP-0006"),
            Employee.Create("Ahmed Mansour", "ahmed.mansour@interface.com", "Principal DevOps Engineer", "Engineering", new DateOnly(2021, 4, 18), 26500m, EmployeeStatus.Active, 1500m, 3200m, 400m, now.AddDays(-45), code: "EMP-0007"),
            Employee.Create("Salma Ibrahim", "salma.ibrahim@interface.com", "UI/UX Lead", "Product", new DateOnly(2022, 10, 3), 16500m, EmployeeStatus.Active, 900m, 2000m, 0m, now.AddDays(-42), code: "EMP-0008"),
            Employee.Create("Mahmoud Adel", "mahmoud.adel@interface.com", "Payroll Accountant", "Finance", new DateOnly(2023, 6, 12), 13200m, EmployeeStatus.Active, 700m, 1200m, 100m, now.AddDays(-40), code: "EMP-0009"),
            Employee.Create("Hana Fathy", "hana.fathy@interface.com", "Talent Acquisition Lead", "Human Resources", new DateOnly(2022, 2, 14), 15000m, EmployeeStatus.Active, 800m, 1800m, 0m, now.AddDays(-38), code: "EMP-0010"),
            Employee.Create("Ziad Sherif", "ziad.sherif@interface.com", "Frontend Engineer", "Engineering", new DateOnly(2024, 8, 1), 13500m, EmployeeStatus.Active, 600m, 1000m, 0m, now.AddDays(-35), code: "EMP-0011"),
            Employee.Create("Dina Nabil", "dina.nabil@interface.com", "Marketing Strategist", "Marketing", new DateOnly(2023, 11, 20), 11800m, EmployeeStatus.Active, 750m, 1200m, 200m, now.AddDays(-32), code: "EMP-0012"),
            Employee.Create("Tamer Essam", "tamer.essam@interface.com", "Operations Manager", "Operations", new DateOnly(2021, 9, 9), 19500m, EmployeeStatus.Active, 1400m, 2200m, 350m, now.AddDays(-30), code: "EMP-0013"),
            Employee.Create("Farah Waleed", "farah.waleed@interface.com", "Junior Software Engineer", "Engineering", new DateOnly(2025, 2, 10), 4800m, EmployeeStatus.Active, 0m, 0m, 0m, now.AddDays(-28), code: "EMP-0014"),
            Employee.Create("Khaled Gamal", "khaled.gamal@interface.com", "Data Engineer", "Engineering", new DateOnly(2023, 1, 25), 17200m, EmployeeStatus.Active, 1000m, 1800m, 150m, now.AddDays(-25), code: "EMP-0015"),
            Employee.Create("Reem Magdy", "reem.magdy@interface.com", "Content Marketing Lead", "Marketing", new DateOnly(2024, 3, 11), 10500m, EmployeeStatus.Active, 500m, 900m, 0m, now.AddDays(-22), code: "EMP-0016"),
            Employee.Create("Bassem Lotfy", "bassem.lotfy@interface.com", "Procurement Specialist", "Operations", new DateOnly(2022, 5, 16), 9200m, EmployeeStatus.Inactive, 400m, 800m, 0m, now.AddDays(-20), code: "EMP-0017"),
            Employee.Create("Laila Ashraf", "laila.ashraf@interface.com", "Senior Product Designer", "Product", new DateOnly(2023, 7, 19), 15800m, EmployeeStatus.Active, 900m, 1600m, 100m, now.AddDays(-18), code: "EMP-0018"),
            Employee.Create("Sherif Hany", "sherif.hany@interface.com", "Finance Director", "Finance", new DateOnly(2020, 11, 2), 28000m, EmployeeStatus.Active, 2000m, 3500m, 500m, now.AddDays(-15), code: "EMP-0019"),
            Employee.Create("Mariam Reda", "mariam.reda@interface.com", "HR Coordinator", "Human Resources", new DateOnly(2024, 9, 15), 7500m, EmployeeStatus.Active, 500m, 0m, 0m, now.AddDays(-12), code: "EMP-0020"),
            Employee.Create("Mostafa Samy", "mostafa.samy@interface.com", "Mobile Engineer (Flutter)", "Engineering", new DateOnly(2023, 4, 8), 16200m, EmployeeStatus.Active, 850m, 1750m, 0m, now.AddDays(-10), code: "EMP-0021"),
            Employee.Create("Yasmin Taha", "yasmin.taha@interface.com", "Growth Marketer", "Marketing", new DateOnly(2022, 12, 1), 12400m, EmployeeStatus.Inactive, 600m, 1100m, 0m, now.AddDays(-8), code: "EMP-0022"),
            Employee.Create("Eslam Fawzy", "eslam.fawzy@interface.com", "IT Support Engineer", "Operations", new DateOnly(2024, 6, 3), 8400m, EmployeeStatus.Active, 450m, 700m, 50m, now.AddDays(-5), code: "EMP-0023"),
            Employee.Create("Nada Hossam", "nada.hossam@interface.com", "Business Analyst", "Product", new DateOnly(2023, 8, 22), 14600m, EmployeeStatus.Inactive, 700m, 1300m, 0m, now.AddDays(-3), code: "EMP-0024")
        };

        var existingEmails = (await dbContext.Employees
            .AsNoTracking()
            .Select(e => e.Email)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var newEmployees = seedEmployees.Where(e => !existingEmails.Contains(e.Email)).ToList();
        if (newEmployees.Count > 0)
        {
            await dbContext.Employees.AddRangeAsync(newEmployees, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            var newAuditLogs = newEmployees.Select(emp =>
                AuditLog.Create(
                    nameof(Employee),
                    emp.Id,
                    "Created",
                    "hr@interface.com",
                    $"Initial employee record [{emp.Code}] created for '{emp.FullName}' ({emp.JobTitle}, {emp.Department}) with base salary {emp.BaseMonthlySalary:F2}.",
                    emp.CreatedAtUtc)).ToList();

            // Add realistic historical salary review updates on a few key employees
            var sara = newEmployees.FirstOrDefault(e => e.Email == "sara.ahmed@interface.com");
            if (sara is not null)
            {
                newAuditLogs.Add(AuditLog.Create(
                    nameof(Employee),
                    sara.Id,
                    "Updated",
                    "hr@interface.com",
                    "Annual compensation review: Base Salary: 16500.00 -> 18000.00; Housing Allowance: 2000.00 -> 2500.00",
                    now.AddDays(-14)));
            }

            await dbContext.AuditLogs.AddRangeAsync(newAuditLogs, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // Backfill missing employee codes for any older rows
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
                    emp.FullName, emp.Email, emp.JobTitle, emp.Department,
                    emp.HireDate, emp.BaseMonthlySalary, emp.Status,
                    emp.TransportAllowance, emp.HousingAllowance, emp.OtherDeductions,
                    now, $"EMP-{seq:D4}");
                seq++;
            }
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // Seed Roles idempotently
        var existingRoleNames = (await dbContext.Roles
            .AsNoTracking()
            .Select(r => r.Name)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var seedRoles = new[]
        {
            Role.Create(UserRoles.HR, "Full HR & Payroll administration access across employees, payslips, users, roles, and audit logs.", Permissions.All, now.AddDays(-60)),
            Role.Create("PayrollManager", "Manages payroll runs, payslip calculations, compensation reviews, and audit logs.", [Permissions.EmployeesRead, Permissions.EmployeesWrite, Permissions.PayrollRead, Permissions.AuditRead], now.AddDays(-45)),
            Role.Create("DepartmentLead", "Views department employees, summaries, and audit trails without destructive access.", [Permissions.EmployeesRead, Permissions.AuditRead], now.AddDays(-30)),
            Role.Create(UserRoles.Employee, "Self-service employee access restricted to viewing own profile and monthly payslip.", [Permissions.PayrollRead], now.AddDays(-60))
        };

        var newRoles = seedRoles.Where(r => !existingRoleNames.Contains(r.Name)).ToList();
        if (newRoles.Count > 0)
        {
            await dbContext.Roles.AddRangeAsync(newRoles, cancellationToken);
            var roleAudits = newRoles.Select(r => AuditLog.Create(
                nameof(Role),
                r.Id,
                "Created",
                "system@interface.com",
                $"Initialized role '{r.Name}' with {r.GetPermissions().Count} permission(s).",
                r.CreatedAtUtc));
            await dbContext.AuditLogs.AddRangeAsync(roleAudits, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // Seed Users idempotently
        var existingUserEmails = (await dbContext.Users
            .AsNoTracking()
            .Select(u => u.Email)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var seedUsers = new[]
        {
            User.Create("hr@interface.com", "HR Administrator", passwordHasher.Hash("Hr@123456"), UserRoles.HR, now.AddDays(-60)),
            User.Create("sara.ahmed@interface.com", "Sara Ahmed", passwordHasher.Hash("Emp@123456"), UserRoles.Employee, now.AddDays(-58), DemoEmployeeId),
            User.Create("sherif.hany@interface.com", "Sherif Hany", passwordHasher.Hash("Payroll@123"), "PayrollManager", now.AddDays(-40)),
            User.Create("hana.fathy@interface.com", "Hana Fathy", passwordHasher.Hash("Hr@123456"), UserRoles.HR, now.AddDays(-35)),
            User.Create("omar.hassan@interface.com", "Omar Hassan", passwordHasher.Hash("Lead@12345"), "DepartmentLead", now.AddDays(-25)),
            User.Create("mona.khaled@interface.com", "Mona Khaled", passwordHasher.Hash("Emp@123456"), UserRoles.Employee, now.AddDays(-15))
        };

        var newUsers = seedUsers.Where(u => !existingUserEmails.Contains(u.Email)).ToList();
        if (newUsers.Count > 0)
        {
            await dbContext.Users.AddRangeAsync(newUsers, cancellationToken);
            var userAudits = newUsers.Select(u => AuditLog.Create(
                nameof(User),
                u.Id,
                "Created",
                "system@interface.com",
                $"Provisioned user account '{u.FullName}' ({u.Email}) with role '{u.Role}'.",
                u.CreatedAtUtc));
            await dbContext.AuditLogs.AddRangeAsync(userAudits, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // Ensure SystemSettings exists and NextNumber is ahead of seeded employee count
        int totalEmployees = await dbContext.Employees.CountAsync(cancellationToken);
        var setting = await dbContext.SystemSettings
            .OrderBy(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (setting is null)
        {
            var createdSetting = SystemSetting.CreateDefault(totalEmployees + 1, now);
            await dbContext.SystemSettings.AddAsync(createdSetting, cancellationToken);
            await dbContext.AuditLogs.AddAsync(
                AuditLog.Create(
                    nameof(SystemSetting),
                    createdSetting.Id,
                    "Created",
                    "system@interface.com",
                    $"Initialized system settings: Company='{createdSetting.CompanyName}', CodeMode=Auto, NextCode='{createdSetting.PreviewNextEmployeeCode()}'.",
                    now),
                cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        else if (setting.EmployeeCodeNextNumber <= totalEmployees)
        {
            setting.Update(
                setting.CompanyName,
                setting.AutoGenerateEmployeeCode,
                setting.EmployeeCodePrefix,
                totalEmployees + 1,
                setting.EmployeeCodePadding,
                setting.DefaultCurrency,
                now);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
