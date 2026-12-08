using Application.Employees;
using Application.Payroll;
using Domain.Employees;
using Domain.Payroll;
using Domain.Users;
using SharedKernel;
using UnitTests.Fakes;

namespace UnitTests.Employees;

public sealed class EmployeeAndPayrollServiceTests
{
    private static readonly DateTime FixedUtcNow = new(2026, 3, 15, 10, 0, 0, DateTimeKind.Utc);

    private static (EmployeeService EmployeeService, PayrollService PayrollService, InMemoryEmployeeRepository Repo, FakeCurrentUser CurrentUser) CreateSut()
    {
        var repo = new InMemoryEmployeeRepository();
        var auditRepo = new InMemoryAuditLogRepository();
        var clock = new FakeDateTimeProvider(FixedUtcNow);
        var currentUser = new FakeCurrentUser { Role = UserRoles.HR };

        var employeeService = new EmployeeService(
            repo,
            auditRepo,
            repo,
            clock,
            currentUser,
            new CreateEmployeeRequestValidator(clock),
            new UpdateEmployeeRequestValidator(clock));

        var config = new PayrollConfiguration(
            [
                new TaxBracket(0m, 5000m, 0.00m),
                new TaxBracket(5000m, 15000m, 0.10m),
                new TaxBracket(15000m, null, 0.20m)
            ],
            0.11m,
            1500m);

        var payrollService = new PayrollService(
            repo,
            new PayrollCalculator(),
            new FakePayrollConfigurationProvider(config),
            currentUser);

        return (employeeService, payrollService, repo, currentUser);
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmail_ReturnsConflict()
    {
        var (service, _, _, _) = CreateSut();
        var request = new CreateEmployeeRequest(
            "Sara Ahmed",
            "sara@interface.com",
            "Engineer",
            "Engineering",
            new DateOnly(2025, 1, 1),
            15000m);

        var first = await service.CreateAsync(request);
        var second = await service.CreateAsync(request with { Email = "SARA@interface.com" });

        Assert.True(first.IsSuccess);
        Assert.True(second.IsFailure);
        Assert.Equal(ErrorType.Conflict, second.Error.Type);
        Assert.Equal("Employee.EmailNotUnique", second.Error.Code);
    }

    [Fact]
    public async Task GetPayslipAsync_EmployeeRoleViewingOwnPayslip_Succeeds()
    {
        var (employeeService, payrollService, _, currentUser) = CreateSut();
        var created = await employeeService.CreateAsync(new CreateEmployeeRequest(
            "Sara Ahmed",
            "sara@interface.com",
            "Engineer",
            "Engineering",
            new DateOnly(2025, 1, 1),
            12000m));

        currentUser.Role = UserRoles.Employee;
        currentUser.EmployeeId = created.Value.Id;

        var payslipResult = await payrollService.GetPayslipAsync(created.Value.Id, "2026-03");

        Assert.True(payslipResult.IsSuccess);
        Assert.Equal(created.Value.Id, payslipResult.Value.EmployeeId);
    }

    [Fact]
    public async Task GetPayslipAsync_EmployeeRoleViewingAnotherEmployee_ReturnsForbidden()
    {
        var (employeeService, payrollService, _, currentUser) = CreateSut();
        var created = await employeeService.CreateAsync(new CreateEmployeeRequest(
            "Omar Hassan",
            "omar@interface.com",
            "Architect",
            "Engineering",
            new DateOnly(2025, 1, 1),
            20000m));

        currentUser.Role = UserRoles.Employee;
        currentUser.EmployeeId = Guid.NewGuid();

        var payslipResult = await payrollService.GetPayslipAsync(created.Value.Id, "2026-03");

        Assert.True(payslipResult.IsFailure);
        Assert.Equal(ErrorType.Forbidden, payslipResult.Error.Type);
    }

    [Fact]
    public async Task DeleteAsync_EmployeeRole_ReturnsForbidden()
    {
        var (employeeService, _, _, currentUser) = CreateSut();
        currentUser.Role = UserRoles.Employee;

        var result = await employeeService.DeleteAsync(Guid.NewGuid());

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    [Fact]
    public async Task CreateAndUpdate_RecordsAuditTrailEntries()
    {
        var (employeeService, _, _, _) = CreateSut();

        var created = await employeeService.CreateAsync(new CreateEmployeeRequest(
            "Mona Khaled",
            "mona@interface.com",
            "HR Specialist",
            "Human Resources",
            new DateOnly(2025, 1, 1),
            10000m));

        Assert.True(created.IsSuccess);

        var updated = await employeeService.UpdateAsync(created.Value.Id, new UpdateEmployeeRequest(
            "Mona Khaled",
            "mona@interface.com",
            "Senior HR Specialist",
            "Human Resources",
            new DateOnly(2025, 1, 1),
            12500m,
            EmployeeStatus.Active));

        Assert.True(updated.IsSuccess);

        var logsResult = await employeeService.GetAuditLogsAsync(created.Value.Id);
        Assert.True(logsResult.IsSuccess);
        Assert.Equal(2, logsResult.Value.Count);
        Assert.Contains(logsResult.Value, l => l.Action == "Created");
        Assert.Contains(logsResult.Value, l => l.Action == "Updated" && l.Details.Contains("10000.00 -> 12500.00"));
    }
}
