using Application.Employees;
using Domain.Employees;
using UnitTests.Fakes;

namespace UnitTests.Employees;

public sealed class EmployeeValidatorTests
{
    private static readonly DateTime FixedUtcNow = new(2026, 3, 15, 10, 0, 0, DateTimeKind.Utc);
    private readonly CreateEmployeeRequestValidator _validator = new(new FakeDateTimeProvider(FixedUtcNow));

    private static CreateEmployeeRequest ValidRequest() => new(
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
    public void Validate_ValidRequest_Passes()
    {
        var result = _validator.Validate(ValidRequest());
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_FullNameExceeds100Chars_Fails()
    {
        var request = ValidRequest() with { FullName = new string('A', 101) };
        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeRequest.FullName));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Validate_InvalidEmail_Fails(string email)
    {
        var request = ValidRequest() with { Email = email };
        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeRequest.Email));
    }

    [Fact]
    public void Validate_FutureHireDate_Fails()
    {
        var request = ValidRequest() with { HireDate = new DateOnly(2026, 3, 16) };
        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeRequest.HireDate));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    public void Validate_NonPositiveBaseSalary_Fails(decimal salary)
    {
        var request = ValidRequest() with { BaseMonthlySalary = salary };
        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeRequest.BaseMonthlySalary));
    }

    [Fact]
    public void Validate_NegativeAllowancesOrDeductions_Fails()
    {
        var request = ValidRequest() with
        {
            TransportAllowance = -1m,
            HousingAllowance = -5m,
            OtherDeductions = -10m
        };

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeRequest.TransportAllowance));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeRequest.HousingAllowance));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeRequest.OtherDeductions));
    }
}
