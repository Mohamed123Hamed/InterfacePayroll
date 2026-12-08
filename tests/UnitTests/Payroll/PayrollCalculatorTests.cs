using Domain.Employees;
using Domain.Payroll;
using SharedKernel;

namespace UnitTests.Payroll;

public sealed class PayrollCalculatorTests
{
    private readonly PayrollCalculator _calculator = new();

    private static PayrollConfiguration DefaultConfig(decimal? cap = 1500m) => new(
        TaxBrackets:
        [
            new TaxBracket(0m, 5000m, 0.00m),
            new TaxBracket(5000m, 15000m, 0.10m),
            new TaxBracket(15000m, null, 0.20m)
        ],
        SocialInsuranceRate: 0.11m,
        SocialInsuranceCap: cap);

    private static Employee CreateEmployee(
        decimal baseSalary,
        decimal transport = 0m,
        decimal housing = 0m,
        decimal otherDeductions = 0m,
        EmployeeStatus status = EmployeeStatus.Active) =>
        Employee.Create(
            "Test Employee",
            "test@interface.com",
            "Engineer",
            "Engineering",
            new DateOnly(2024, 1, 1),
            baseSalary,
            status,
            transport,
            housing,
            otherDeductions,
            new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));

    [Fact]
    public void Calculate_HappyPath_ComputesProgressiveTaxCappedInsuranceAndNet()
    {
        // Gross = 18000 + 1200 + 2500 = 21700
        // Tax: 0..5000 @ 0% = 0; 5000..15000 @ 10% = 1000; 15000..21700 @ 20% = 1340 -> Total Tax = 2340
        // Social Insurance: 18000 * 11% = 1980 -> capped at 1500
        // Other Deductions: 300
        // Total Deductions = 2340 + 1500 + 300 = 4140
        // Net = 21700 - 4140 = 17560
        var employee = CreateEmployee(18000m, transport: 1200m, housing: 2500m, otherDeductions: 300m);

        var result = _calculator.Calculate(employee, "2026-03", DefaultConfig());

        Assert.True(result.IsSuccess);
        var payslip = result.Value;
        Assert.Equal(21700m, payslip.GrossSalary);
        Assert.Equal(3700m, payslip.TotalAllowances);
        Assert.Equal(2340m, payslip.IncomeTax);
        Assert.Equal(1500m, payslip.SocialInsurance);
        Assert.Equal(300m, payslip.OtherDeductions);
        Assert.Equal(4140m, payslip.TotalDeductions);
        Assert.Equal(17560m, payslip.NetSalary);
        Assert.Equal(3, payslip.TaxBreakdown.Count);
    }

    [Fact]
    public void Calculate_ZeroAllowances_WorksCorrectly()
    {
        var employee = CreateEmployee(10000m, transport: 0m, housing: 0m, otherDeductions: 0m);

        var result = _calculator.Calculate(employee, "2026-03", DefaultConfig());

        Assert.True(result.IsSuccess);
        Assert.Equal(0m, result.Value.TotalAllowances);
        Assert.Equal(10000m, result.Value.GrossSalary);
        Assert.Equal(500m, result.Value.IncomeTax);
        Assert.Equal(1100m, result.Value.SocialInsurance);
        Assert.Equal(8400m, result.Value.NetSalary);
    }

    [Theory]
    [InlineData(5000.00, 0.00)]
    [InlineData(15000.00, 1000.00)]
    [InlineData(15001.00, 1000.20)]
    public void Calculate_ExactBracketBoundaries_ComputesAccurateTax(decimal baseSalary, decimal expectedTax)
    {
        var employee = CreateEmployee(baseSalary);

        var result = _calculator.Calculate(employee, "2026-03", DefaultConfig());

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedTax, result.Value.IncomeTax);
    }

    [Fact]
    public void Calculate_SocialInsuranceWithoutCap_DoesNotCapAmount()
    {
        var employee = CreateEmployee(20000m);

        var result = _calculator.Calculate(employee, "2026-03", DefaultConfig(cap: null));

        Assert.True(result.IsSuccess);
        Assert.Equal(2200m, result.Value.SocialInsurance);
    }

    [Fact]
    public void Calculate_RoundingAwayFromZero_RoundsHalfUpConsistently()
    {
        // Base = 10000.05 -> Social insurance = 10000.05 * 0.11 = 1100.0055 -> 1100.01
        // Tax on 5000.05 @ 10% = 500.005 -> AwayFromZero => 500.01
        var employee = CreateEmployee(10000.05m);

        var result = _calculator.Calculate(employee, "2026-03", DefaultConfig());

        Assert.True(result.IsSuccess);
        Assert.Equal(500.01m, result.Value.IncomeTax);
        Assert.Equal(1100.01m, result.Value.SocialInsurance);
        Assert.Equal(8400.03m, result.Value.NetSalary);
    }

    [Fact]
    public void Calculate_InactiveEmployee_ReturnsProblemFailure()
    {
        var employee = CreateEmployee(12000m, status: EmployeeStatus.Inactive);

        var result = _calculator.Calculate(employee, "2026-03", DefaultConfig());

        Assert.True(result.IsFailure);
        Assert.Equal("Employee.Inactive", result.Error.Code);
        Assert.Equal(ErrorType.Problem, result.Error.Type);
    }

    [Theory]
    [InlineData("")]
    [InlineData("2026-13")]
    [InlineData("2026-00")]
    [InlineData("2026/03")]
    [InlineData("03-2026")]
    public void Calculate_InvalidMonthFormat_ReturnsValidationFailure(string month)
    {
        var employee = CreateEmployee(10000m);

        var result = _calculator.Calculate(employee, month, DefaultConfig());

        Assert.True(result.IsFailure);
        Assert.Equal("Payroll.InvalidMonth", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public void Calculate_DeductionsExceedGross_ReturnsProblemFailure()
    {
        var employee = CreateEmployee(5000m, otherDeductions: 4900m);

        var result = _calculator.Calculate(employee, "2026-03", DefaultConfig());

        Assert.True(result.IsFailure);
        Assert.Equal("Payroll.NetSalaryNegative", result.Error.Code);
    }

    [Fact]
    public void Calculate_EmptyTaxBrackets_ReturnsInvalidConfigurationFailure()
    {
        var employee = CreateEmployee(10000m);
        var invalidConfig = new PayrollConfiguration([], 0.11m, 1500m);

        var result = _calculator.Calculate(employee, "2026-03", invalidConfig);

        Assert.True(result.IsFailure);
        Assert.Equal("Payroll.InvalidConfiguration", result.Error.Code);
    }
}
