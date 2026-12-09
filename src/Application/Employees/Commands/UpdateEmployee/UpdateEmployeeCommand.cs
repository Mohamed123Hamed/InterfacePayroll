using Application.Abstractions.Messaging;
using Domain.Employees;

namespace Application.Employees.Commands.UpdateEmployee;

public sealed record UpdateEmployeeCommand(
    Guid Id,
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
    string? Code = null) : ICommand<EmployeeResponse>;
