using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Employees;
using Domain.Users;
using SharedKernel;

namespace Application.Employees.Queries.Metadata;

public sealed record GetDepartmentsQuery : IQuery<IReadOnlyList<string>>;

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

public sealed record GetEmployeeSummaryQuery : IQuery<EmployeeSummaryResponse>;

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

public sealed record GetEmployeeAuditLogsQuery(Guid EmployeeId) : IQuery<IReadOnlyList<AuditLogResponse>>;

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
