namespace Domain.Payroll;

/// <summary>
/// Open/Closed strategy contract for income tax calculation.
/// New tax regimes can be introduced by registering an alternative implementation.
/// </summary>
public interface ITaxCalculationStrategy
{
    (IReadOnlyList<TaxBracketBreakdown> Breakdown, decimal TotalTax) Calculate(
        decimal taxableGross,
        IReadOnlyList<TaxBracket> brackets);
}

/// <summary>
/// Open/Closed strategy contract for social insurance calculation.
/// </summary>
public interface ISocialInsuranceCalculator
{
    decimal Calculate(decimal baseSalary, decimal rate, decimal? cap);
}

public sealed class ProgressiveTaxStrategy : ITaxCalculationStrategy
{
    public (IReadOnlyList<TaxBracketBreakdown> Breakdown, decimal TotalTax) Calculate(
        decimal taxableGross,
        IReadOnlyList<TaxBracket> brackets)
    {
        var orderedBrackets = brackets.OrderBy(b => b.MinAmount).ToList();
        var breakdown = new List<TaxBracketBreakdown>(orderedBrackets.Count);
        decimal totalTax = 0m;

        foreach (var bracket in orderedBrackets)
        {
            if (taxableGross <= bracket.MinAmount)
            {
                break;
            }

            decimal upperBound = bracket.MaxAmount ?? taxableGross;
            decimal sliceTop = Math.Min(taxableGross, upperBound);
            decimal taxableInBracket = Money.Round(Math.Max(0m, sliceTop - bracket.MinAmount));

            if (taxableInBracket <= 0m)
            {
                continue;
            }

            decimal bracketTax = Money.Round(taxableInBracket * bracket.Rate);
            totalTax = Money.Round(totalTax + bracketTax);

            breakdown.Add(new TaxBracketBreakdown(
                MinAmount: bracket.MinAmount,
                MaxAmount: bracket.MaxAmount,
                Rate: bracket.Rate,
                TaxableAmount: taxableInBracket,
                TaxAmount: bracketTax));
        }

        return (breakdown, totalTax);
    }
}

public sealed class CappedSocialInsuranceCalculator : ISocialInsuranceCalculator
{
    public decimal Calculate(decimal baseSalary, decimal rate, decimal? cap)
    {
        decimal raw = Money.Round(baseSalary * rate);
        return cap.HasValue && raw > cap.Value
            ? Money.Round(cap.Value)
            : raw;
    }
}
