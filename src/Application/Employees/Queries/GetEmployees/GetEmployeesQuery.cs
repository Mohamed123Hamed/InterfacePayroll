using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Employees;
using Domain.Users;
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

public sealed class GetEmployeesQueryHandler(
    IEmployeeRepository employeeRepository,
    ICurrentUser currentUser) : IQueryHandler<GetEmployeesQuery, PagedResult<EmployeeResponse>>
{
    private const int MaxPageSize = 100;

    public async Task<Result<PagedResult<EmployeeResponse>>> Handle(
        GetEmployeesQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<PagedResult<EmployeeResponse>>(AuthErrors.Forbidden);
        }

        int page = query.Page < 1 ? 1 : query.Page;
        int pageSize = query.PageSize < 1 ? 10 : Math.Min(query.PageSize, MaxPageSize);

        var paged = await employeeRepository.GetPagedAsync(
            page,
            pageSize,
            query.Search,
            query.Department,
            query.Status,
            query.MinSalary,
            query.MaxSalary,
            query.SortBy,
            query.SortDir,
            cancellationToken);

        var mapped = paged.Items.Select(EmployeeResponse.FromEntity).ToList();
        return Result.Success(new PagedResult<EmployeeResponse>(mapped, paged.Page, paged.PageSize, paged.TotalCount));
    }
}
