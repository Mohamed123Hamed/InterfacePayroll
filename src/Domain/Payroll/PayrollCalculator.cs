using Domain.Employees;
using SharedKernel;

namespace Domain.Payroll;

public interface IPayrollCalculator
{
    Result<Payslip> Calculate(Employee employee, string month, PayrollConfiguration configuration);
}

public sealed class PayrollCalculator(
    ITaxCalculationStrategy taxStrategy,
    ISocialInsuranceCalculator socialInsuranceCalculator) : IPayrollCalculator
{
    public PayrollCalculator()
        : this(new ProgressiveTaxStrategy(), new CappedSocialInsuranceCalculator())
    {
    }

    public Result<Payslip> Calculate(Employee employee, string month, PayrollConfiguration configuration)
    {
        if (employee.Status != EmployeeStatus.Active)
        {
            return Result.Failure<Payslip>(EmployeeErrors.InactiveForPayroll(employee.Id));
        }

        if (!IsValidMonthFormat(month))
        {
            return Result.Failure<Payslip>(PayrollErrors.InvalidMonth(month));
        }

        var configValidation = ValidateConfiguration(configuration);
        if (configValidation.IsFailure)
        {
            return Result.Failure<Payslip>(configValidation.Error);
        }

        decimal baseSalary = Money.Round(employee.BaseMonthlySalary);
        decimal transportAllowance = Money.Round(employee.TransportAllowance);
        decimal housingAllowance = Money.Round(employee.HousingAllowance);
        decimal totalAllowances = Money.Round(transportAllowance + housingAllowance);
        decimal grossSalary = Money.Round(baseSalary + totalAllowances);

        var (taxBreakdown, incomeTax) = taxStrategy.Calculate(grossSalary, configuration.TaxBrackets);
        decimal socialInsurance = socialInsuranceCalculator.Calculate(
            baseSalary,
            configuration.SocialInsuranceRate,
            configuration.SocialInsuranceCap);

        decimal otherDeductions = Money.Round(employee.OtherDeductions);
        decimal totalDeductions = Money.Round(incomeTax + socialInsurance + otherDeductions);

        if (totalDeductions > grossSalary)
        {
            return Result.Failure<Payslip>(PayrollErrors.NetSalaryNegative(grossSalary, totalDeductions));
        }

        decimal netSalary = Money.Round(grossSalary - totalDeductions);

        var payslip = new Payslip(
            EmployeeId: employee.Id,
            EmployeeName: employee.FullName,
            Department: employee.Department,
            JobTitle: employee.JobTitle,
            Month: month,
            BaseSalary: baseSalary,
            TransportAllowance: transportAllowance,
            HousingAllowance: housingAllowance,
            TotalAllowances: totalAllowances,
            GrossSalary: grossSalary,
            TaxBreakdown: taxBreakdown,
            IncomeTax: incomeTax,
            SocialInsuranceRate: configuration.SocialInsuranceRate,
            SocialInsuranceCap: configuration.SocialInsuranceCap,
            SocialInsurance: socialInsurance,
            OtherDeductions: otherDeductions,
            TotalDeductions: totalDeductions,
            NetSalary: netSalary,
            RoundingRule: Money.RoundingRuleDescription);

        return Result.Success(payslip);
    }

    private static Result ValidateConfiguration(PayrollConfiguration configuration)
    {
        if (configuration.TaxBrackets is null || configuration.TaxBrackets.Count == 0)
        {
            return Result.Failure(PayrollErrors.InvalidConfiguration("At least one tax bracket must be configured."));
        }

        if (configuration.SocialInsuranceRate < 0m || configuration.SocialInsuranceRate > 1m)
        {
            return Result.Failure(PayrollErrors.InvalidConfiguration("Social insurance rate must be between 0 and 1."));
        }

        if (configuration.SocialInsuranceCap is < 0m)
        {
            return Result.Failure(PayrollErrors.InvalidConfiguration("Social insurance cap cannot be negative."));
        }

        foreach (var bracket in configuration.TaxBrackets)
        {
            if (bracket.MinAmount < 0m)
            {
                return Result.Failure(PayrollErrors.InvalidConfiguration("Tax bracket minimum amount cannot be negative."));
            }

            if (bracket.MaxAmount.HasValue && bracket.MaxAmount.Value <= bracket.MinAmount)
            {
                return Result.Failure(PayrollErrors.InvalidConfiguration("Tax bracket max amount must be greater than min amount."));
            }

            if (bracket.Rate < 0m || bracket.Rate > 1m)
            {
                return Result.Failure(PayrollErrors.InvalidConfiguration("Tax bracket rate must be between 0 and 1."));
            }
        }

        return Result.Success();
    }

    private static bool IsValidMonthFormat(string month)
    {
        if (string.IsNullOrWhiteSpace(month) || month.Length != 7 || month[4] != '-')
        {
            return false;
        }

        return int.TryParse(month[..4], out int year)
            && int.TryParse(month[5..7], out int monthNum)
            && year is >= 1900 and <= 2100
            && monthNum is >= 1 and <= 12;
    }
}
