namespace Domain.Payroll;

public sealed record TaxBracketBreakdown(
    decimal MinAmount,
    decimal? MaxAmount,
    decimal Rate,
    decimal TaxableAmount,
    decimal TaxAmount);

public sealed record Payslip(
    Guid EmployeeId,
    string EmployeeName,
    string Department,
    string JobTitle,
    string Month,
    decimal BaseSalary,
    decimal TransportAllowance,
    decimal HousingAllowance,
    decimal TotalAllowances,
    decimal GrossSalary,
    IReadOnlyList<TaxBracketBreakdown> TaxBreakdown,
    decimal IncomeTax,
    decimal SocialInsuranceRate,
    decimal? SocialInsuranceCap,
    decimal SocialInsurance,
    decimal OtherDeductions,
    decimal TotalDeductions,
    decimal NetSalary,
    string RoundingRule);
