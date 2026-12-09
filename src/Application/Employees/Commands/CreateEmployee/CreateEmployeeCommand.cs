using Application.Abstractions.Messaging;
using Domain.Employees;

namespace Application.Employees.Commands.CreateEmployee;

public sealed record CreateEmployeeCommand(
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
    string? Code = null) : ICommand<EmployeeResponse>;
