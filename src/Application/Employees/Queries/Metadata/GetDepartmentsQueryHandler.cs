using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Users;
using SharedKernel;

namespace Application.Employees.Queries.Metadata;

public sealed class GetDepartmentsQueryHandler(
    IEmployeeRepository employeeRepository,
    ICurrentUser currentUser) : IQueryHandler<GetDepartmentsQuery, IReadOnlyList<string>>
{
    public async Task<Result<IReadOnlyList<string>>> Handle(
        GetDepartmentsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<IReadOnlyList<string>>(AuthErrors.Forbidden);
        }

        var departments = await employeeRepository.GetDepartmentsAsync(cancellationToken);
        return Result.Success(departments);
    }
}
