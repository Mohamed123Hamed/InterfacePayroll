using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Employees;
using Domain.Users;
using SharedKernel;

namespace Application.Employees.Queries.Metadata;

public sealed class GetEmployeeAuditLogsQueryHandler(
    IEmployeeRepository employeeRepository,
    IAuditLogRepository auditLogRepository,
    ICurrentUser currentUser) : IQueryHandler<GetEmployeeAuditLogsQuery, IReadOnlyList<AuditLogResponse>>
{
    public async Task<Result<IReadOnlyList<AuditLogResponse>>> Handle(
        GetEmployeeAuditLogsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<IReadOnlyList<AuditLogResponse>>(AuthErrors.Forbidden);
        }

        var employee = await employeeRepository.GetByIdAsync(query.EmployeeId, cancellationToken);
        if (employee is null)
        {
            return Result.Failure<IReadOnlyList<AuditLogResponse>>(EmployeeErrors.NotFound(query.EmployeeId));
        }

        var logs = await auditLogRepository.GetByEntityAsync(nameof(Employee), query.EmployeeId, cancellationToken);
        IReadOnlyList<AuditLogResponse> mapped = logs.Select(AuditLogResponse.FromEntity).ToList();
        return Result.Success(mapped);
    }
}
