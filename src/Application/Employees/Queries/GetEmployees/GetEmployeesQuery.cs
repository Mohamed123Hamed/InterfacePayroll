using Application.Abstractions.Messaging;
using Domain.Employees;
using SharedKernel;

namespace Application.Employees.Queries.GetEmployees;

public sealed record GetEmployeesQuery(
    int Page = 1,
    int PageSize = 10,
    string? Search = null,
    string? Department = null,
    EmployeeStatus? Status = null,
    decimal? MinSalary = null,
    decimal? MaxSalary = null,
    string? SortBy = null,
    string? SortDir = null) : IQuery<PagedResult<EmployeeResponse>>;
