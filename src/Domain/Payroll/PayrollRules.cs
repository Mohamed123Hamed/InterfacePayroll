namespace Domain.Payroll;

public sealed record TaxBracket(
    decimal MinAmount,
    decimal? MaxAmount,
    decimal Rate);

public sealed record PayrollConfiguration(
    IReadOnlyList<TaxBracket> TaxBrackets,
    decimal SocialInsuranceRate,
    decimal? SocialInsuranceCap);
