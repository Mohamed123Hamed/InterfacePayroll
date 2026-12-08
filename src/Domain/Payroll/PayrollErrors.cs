using SharedKernel;

namespace Domain.Payroll;

public static class PayrollErrors
{
    public static Error InvalidMonth(string month) =>
        Error.Validation("Payroll.InvalidMonth", $"Month '{month}' is invalid. Expected format is YYYY-MM (e.g., 2026-03).");

    public static Error InvalidConfiguration(string reason) =>
        Error.Problem("Payroll.InvalidConfiguration", $"Payroll configuration is invalid: {reason}");

    public static Error NetSalaryNegative(decimal gross, decimal totalDeductions) =>
        Error.Problem(
            "Payroll.NetSalaryNegative",
            $"Calculated deductions ({totalDeductions:F2}) exceed gross salary ({gross:F2}). Please review deductions.");
}
