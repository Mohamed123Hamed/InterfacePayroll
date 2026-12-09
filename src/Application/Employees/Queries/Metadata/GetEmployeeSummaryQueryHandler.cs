using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Users;
using SharedKernel;

namespace Application.Employees.Queries.Metadata;

public sealed class GetEmployeeSummaryQueryHandler(
    IEmployeeRepository employeeRepository,
    ICurrentUser currentUser) : IQueryHandler<GetEmployeeSummaryQuery, EmployeeSummaryResponse>
{
    public async Task<Result<EmployeeSummaryResponse>> Handle(
        GetEmployeeSummaryQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<EmployeeSummaryResponse>(AuthErrors.Forbidden);
        }

        var summary = await employeeRepository.GetSummaryAsync(cancellationToken);
        return Result.Success(summary);
    }
}
