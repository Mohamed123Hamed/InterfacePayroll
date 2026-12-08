using Domain.Employees;

namespace Application.Employees;

public sealed record EmployeeResponse(
    Guid Id,
    string Code,
    string FullName,
    string Email,
    string JobTitle,
    string Department,
    DateOnly HireDate,
    decimal BaseMonthlySalary,
    decimal TransportAllowance,
    decimal HousingAllowance,
    decimal OtherDeductions,
    EmployeeStatus Status,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc)
{
    public static EmployeeResponse FromEntity(Employee employee) => new(
        employee.Id,
        employee.Code,
        employee.FullName,
        employee.Email,
        employee.JobTitle,
        employee.Department,
        employee.HireDate,
        employee.BaseMonthlySalary,
        employee.TransportAllowance,
        employee.HousingAllowance,
        employee.OtherDeductions,
        employee.Status,
        employee.CreatedAtUtc,
        employee.UpdatedAtUtc);
}

public sealed record CreateEmployeeRequest(
    string FullName,
    string Email,
    string JobTitle,
    string Department,
    DateOnly HireDate,
    decimal BaseMonthlySalary,
    EmployeeStatus Status = EmployeeStatus.Active,
    decimal TransportAllowance = 0m,
    decimal HousingAllowance = 0m,
    decimal OtherDeductions = 0m,
    string? Code = null);

public sealed record UpdateEmployeeRequest(
    string FullName,
    string Email,
    string JobTitle,
    string Department,
    DateOnly HireDate,
    decimal BaseMonthlySalary,
    EmployeeStatus Status,
    decimal TransportAllowance = 0m,
    decimal HousingAllowance = 0m,
    decimal OtherDeductions = 0m,
    string? Code = null);

public sealed record EmployeeQueryParameters(
    int Page = 1,
    int PageSize = 10,
    string? Search = null,
    string? Department = null,
    EmployeeStatus? Status = null,
    decimal? MinSalary = null,
    decimal? MaxSalary = null,
    string? SortBy = null,
    string? SortDir = null);

public sealed record EmployeeSummaryResponse(
    int TotalEmployees,
    int ActiveEmployees,
    int InactiveEmployees,
    int DepartmentCount,
    decimal TotalMonthlyBasePayroll,
    decimal AverageBaseSalary);

public sealed record AuditLogResponse(
    Guid Id,
    string EntityName,
    Guid EntityId,
    string Action,
    string PerformedBy,
    string Details,
    DateTime TimestampUtc)
{
    public static AuditLogResponse FromEntity(Domain.Audit.AuditLog log) => new(
        log.Id,
        log.EntityName,
        log.EntityId,
        log.Action,
        log.PerformedBy,
        log.Details,
        log.CreatedAtUtc);
}
