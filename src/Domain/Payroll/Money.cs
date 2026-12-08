namespace Domain.Payroll;

/// <summary>
/// Centralizes monetary rounding to avoid IEEE-754 floating-point drift.
/// Uses decimal (base-10) with MidpointRounding.AwayFromZero to 2 decimal places.
/// </summary>
public static class Money
{
    public const int DecimalPlaces = 2;
    public const MidpointRounding RoundingMode = MidpointRounding.AwayFromZero;
    public const string RoundingRuleDescription = "MidpointRounding.AwayFromZero to 2 decimal places (standard commercial half-up rounding on decimal)";

    public static decimal Round(decimal amount) =>
        Math.Round(amount, DecimalPlaces, RoundingMode);
}
