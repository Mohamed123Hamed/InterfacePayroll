using Application.Employees.Commands.CreateEmployee;
using Application.Employees.Commands.DeleteEmployee;
using Application.Employees.Commands.UpdateEmployee;
using Application.Employees.Queries.Metadata;
using Application.Payroll.Queries.GetPayslip;
using Domain.Employees;
using Domain.Payroll;
using Domain.Users;
using SharedKernel;
using UnitTests.Fakes;

namespace UnitTests.Employees;

public sealed class EmployeeAndPayrollHandlerTests
{
    private static readonly DateTime FixedUtcNow = new(2026, 3, 15, 10, 0, 0, DateTimeKind.Utc);

    private static (
        CreateEmployeeCommandHandler CreateHandler,
        UpdateEmployeeCommandHandler UpdateHandler,
        DeleteEmployeeCommandHandler DeleteHandler,
        GetEmployeeAuditLogsQueryHandler AuditHandler,
        GetPayslipQueryHandler PayslipHandler,
        FakeCurrentUser CurrentUser) CreateSut()
    {
        var repo = new InMemoryEmployeeRepository();
        var auditRepo = new InMemoryAuditLogRepository();
        var settingRepo = new FakeSystemSettingRepository();
        var clock = new FakeDateTimeProvider(FixedUtcNow);
        var currentUser = new FakeCurrentUser { Role = UserRoles.HR };

        var config = new PayrollConfiguration(
            [
                new TaxBracket(0m, 5000m, 0.00m),
                new TaxBracket(5000m, 15000m, 0.10m),
                new TaxBracket(15000m, null, 0.20m)
            ],
            0.11m,
            1500m);

        return (
            new CreateEmployeeCommandHandler(repo, auditRepo, settingRepo, repo, clock, currentUser),
            new UpdateEmployeeCommandHandler(repo, auditRepo, repo, clock, currentUser),
            new DeleteEmployeeCommandHandler(repo, auditRepo, repo, clock, currentUser),
            new GetEmployeeAuditLogsQueryHandler(repo, auditRepo, currentUser),
            new GetPayslipQueryHandler(repo, new PayrollCalculator(), new FakePayrollConfigurationProvider(config), currentUser),
            currentUser);
    }

    [Fact]
    public async Task CreateCommand_DuplicateEmail_ReturnsConflict()
    {
        var (createHandler, _, _, _, _, _) = CreateSut();
        var command = new CreateEmployeeCommand(
            "Sara Ahmed",
            "sara@interface.com",
            "Engineer",
            "Engineering",
            new DateOnly(2025, 1, 1),
            15000m);

        var first = await createHandler.Handle(command);
        var second = await createHandler.Handle(command with { Email = "SARA@interface.com" });

        Assert.True(first.IsSuccess);
        Assert.True(second.IsFailure);
        Assert.Equal(ErrorType.Conflict, second.Error.Type);
        Assert.Equal("Employee.EmailNotUnique", second.Error.Code);
    }

    [Fact]
    public async Task GetPayslipQuery_EmployeeRoleViewingOwnPayslip_Succeeds()
    {
        var (createHandler, _, _, _, payslipHandler, currentUser) = CreateSut();
        var created = await createHandler.Handle(new CreateEmployeeCommand(
            "Sara Ahmed",
            "sara@interface.com",
            "Engineer",
            "Engineering",
            new DateOnly(2025, 1, 1),
            12000m));

        currentUser.Role = UserRoles.Employee;
        currentUser.EmployeeId = created.Value.Id;

        var payslipResult = await payslipHandler.Handle(new GetPayslipQuery(created.Value.Id, "2026-03"));

        Assert.True(payslipResult.IsSuccess);
        Assert.Equal(created.Value.Id, payslipResult.Value.EmployeeId);
    }

    [Fact]
    public async Task GetPayslipQuery_EmployeeRoleViewingAnotherEmployee_ReturnsForbidden()
    {
        var (createHandler, _, _, _, payslipHandler, currentUser) = CreateSut();
        var created = await createHandler.Handle(new CreateEmployeeCommand(
            "Omar Hassan",
            "omar@interface.com",
            "Architect",
            "Engineering",
            new DateOnly(2025, 1, 1),
            20000m));

        currentUser.Role = UserRoles.Employee;
        currentUser.EmployeeId = Guid.NewGuid();

        var payslipResult = await payslipHandler.Handle(new GetPayslipQuery(created.Value.Id, "2026-03"));

        Assert.True(payslipResult.IsFailure);
        Assert.Equal(ErrorType.Forbidden, payslipResult.Error.Type);
    }

    [Fact]
    public async Task DeleteCommand_EmployeeRole_ReturnsForbidden()
    {
        var (_, _, deleteHandler, _, _, currentUser) = CreateSut();
        currentUser.Role = UserRoles.Employee;

        var result = await deleteHandler.Handle(new DeleteEmployeeCommand(Guid.NewGuid()));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    [Fact]
    public async Task CreateAndUpdateCommands_RecordAuditTrailEntries()
    {
        var (createHandler, updateHandler, _, auditHandler, _, _) = CreateSut();

        var created = await createHandler.Handle(new CreateEmployeeCommand(
            "Mona Khaled",
            "mona@interface.com",
            "HR Specialist",
            "Human Resources",
            new DateOnly(2025, 1, 1),
            10000m));

        Assert.True(created.IsSuccess);

        var updated = await updateHandler.Handle(new UpdateEmployeeCommand(
            created.Value.Id,
            "Mona Khaled",
            "mona@interface.com",
            "Senior HR Specialist",
            "Human Resources",
            new DateOnly(2025, 1, 1),
            12500m,
            EmployeeStatus.Active));

        Assert.True(updated.IsSuccess);

        var logsResult = await auditHandler.Handle(new GetEmployeeAuditLogsQuery(created.Value.Id));
        Assert.True(logsResult.IsSuccess);
        Assert.Equal(2, logsResult.Value.Count);
        Assert.Contains(logsResult.Value, l => l.Action == "Created");
        Assert.Contains(logsResult.Value, l => l.Action == "Updated" && l.Details.Contains("10000.00 -> 12500.00"));
    }

    [Fact]
    public async Task CreateCommand_AutoGeneratesSequentialCode_AndRejectsMissingCodeInManualMode()
    {
        var repo = new InMemoryEmployeeRepository();
        var auditRepo = new InMemoryAuditLogRepository();
        var settingRepo = new FakeSystemSettingRepository();
        var clock = new FakeDateTimeProvider(FixedUtcNow);
        var currentUser = new FakeCurrentUser { Role = UserRoles.HR };
        var handler = new CreateEmployeeCommandHandler(repo, auditRepo, settingRepo, repo, clock, currentUser);

        var first = await handler.Handle(new CreateEmployeeCommand(
            "User One", "one@interface.com", "Dev", "Eng", new DateOnly(2025, 1, 1), 10000m));
        Assert.True(first.IsSuccess);
        Assert.Equal("EMP-0001", first.Value.Code);

        settingRepo.Setting.Update("Interface", autoGenerateEmployeeCode: false, "EMP-", 2, 4, "USD", FixedUtcNow);

        var missingCode = await handler.Handle(new CreateEmployeeCommand(
            "User Two", "two@interface.com", "Dev", "Eng", new DateOnly(2025, 1, 1), 10000m));
        Assert.True(missingCode.IsFailure);
        Assert.Equal("Employee.CodeRequired", missingCode.Error.Code);

        var manualCode = await handler.Handle(new CreateEmployeeCommand(
            "User Two", "two@interface.com", "Dev", "Eng", new DateOnly(2025, 1, 1), 10000m, Code: "CUSTOM-99"));
        Assert.True(manualCode.IsSuccess);
        Assert.Equal("CUSTOM-99", manualCode.Value.Code);
    }
}
