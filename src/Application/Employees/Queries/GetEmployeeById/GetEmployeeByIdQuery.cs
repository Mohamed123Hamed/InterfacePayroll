using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Employees;
using Domain.Users;
using SharedKernel;

namespace Application.Employees.Queries.GetEmployeeById;

public sealed record GetEmployeeByIdQuery(Guid Id) : IQuery<EmployeeResponse>;

public sealed class GetEmployeeByIdQueryHandler(
    IEmployeeRepository employeeRepository,
    ICurrentUser currentUser) : IQueryHandler<GetEmployeeByIdQuery, EmployeeResponse>
{
    public async Task<Result<EmployeeResponse>> Handle(
        GetEmployeeByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr && currentUser.EmployeeId != query.Id)
        {
            return Result.Failure<EmployeeResponse>(AuthErrors.Forbidden);
        }

        var employee = await employeeRepository.GetByIdReadOnlyAsync(query.Id, cancellationToken);
        if (employee is null)
        {
            return Result.Failure<EmployeeResponse>(EmployeeErrors.NotFound(query.Id));
        }

        return Result.Success(EmployeeResponse.FromEntity(employee));
    }
}
