using Application.Employees.Commands.CreateEmployee;
using Domain.Employees;
using UnitTests.Fakes;

namespace UnitTests.Employees;

public sealed class EmployeeValidatorTests
{
    private static readonly DateTime FixedUtcNow = new(2026, 3, 15, 10, 0, 0, DateTimeKind.Utc);
    private readonly CreateEmployeeCommandValidator _validator = new(new FakeDateTimeProvider(FixedUtcNow));

    private static CreateEmployeeCommand ValidCommand() => new(
        FullName: "Ahmed Ali",
        Email: "ahmed.ali@interface.com",
        JobTitle: "Software Engineer",
        Department: "Engineering",
        HireDate: new DateOnly(2026, 3, 15),
        BaseMonthlySalary: 12000m,
        Status: EmployeeStatus.Active,
        TransportAllowance: 500m,
        HousingAllowance: 1000m,
        OtherDeductions: 0m);

    [Fact]
    public void Validate_ValidCommand_Passes()
    {
        var result = _validator.Validate(ValidCommand());
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_FullNameExceeds100Chars_Fails()
    {
        var command = ValidCommand() with { FullName = new string('A', 101) };
        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeCommand.FullName));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Validate_InvalidEmail_Fails(string email)
    {
        var command = ValidCommand() with { Email = email };
        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeCommand.Email));
    }

    [Fact]
    public void Validate_FutureHireDate_Fails()
    {
        var command = ValidCommand() with { HireDate = new DateOnly(2026, 3, 16) };
        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeCommand.HireDate));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    public void Validate_NonPositiveBaseSalary_Fails(decimal salary)
    {
        var command = ValidCommand() with { BaseMonthlySalary = salary };
        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeCommand.BaseMonthlySalary));
    }

    [Fact]
    public void Validate_NegativeAllowancesOrDeductions_Fails()
    {
        var command = ValidCommand() with
        {
            TransportAllowance = -1m,
            HousingAllowance = -5m,
            OtherDeductions = -10m
        };

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeCommand.TransportAllowance));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeCommand.HousingAllowance));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeCommand.OtherDeductions));
    }
}
