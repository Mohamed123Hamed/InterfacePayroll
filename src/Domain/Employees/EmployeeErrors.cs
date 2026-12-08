using SharedKernel;

namespace Domain.Employees;

public static class EmployeeErrors
{
    public static Error NotFound(Guid employeeId) =>
        Error.NotFound("Employee.NotFound", $"Employee with ID '{employeeId}' was not found.");

    public static Error EmailNotUnique(string email) =>
        Error.Conflict("Employee.EmailNotUnique", $"An employee with email '{email}' already exists.");

    public static Error CodeNotUnique(string code) =>
        Error.Conflict("Employee.CodeNotUnique", $"An employee with code '{code}' already exists.");

    public static readonly Error CodeRequired =
        Error.Validation("Employee.CodeRequired", "Employee code is required when automatic code generation is disabled.");

    public static Error InactiveForPayroll(Guid employeeId) =>
        Error.Problem("Employee.Inactive", $"Cannot generate a payslip for inactive employee '{employeeId}'.");
}
