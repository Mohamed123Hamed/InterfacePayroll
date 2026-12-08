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
                    DemoEmployeeId),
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
                    now),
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
                    now),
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
                    now),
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
                    now),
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
                    now)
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

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
