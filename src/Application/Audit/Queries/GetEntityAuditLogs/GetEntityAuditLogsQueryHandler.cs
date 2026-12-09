using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Application.Employees;
using Domain.Users;
using SharedKernel;

namespace Application.Audit;

public sealed class GetEntityAuditLogsQueryHandler(
    IAuditLogRepository auditLogRepository,
    ICurrentUser currentUser) : IQueryHandler<GetEntityAuditLogsQuery, IReadOnlyList<AuditLogResponse>>
{
    public async Task<Result<IReadOnlyList<AuditLogResponse>>> Handle(
        GetEntityAuditLogsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<IReadOnlyList<AuditLogResponse>>(AuthErrors.Forbidden);
        }

        var logs = await auditLogRepository.GetByEntityAsync(query.EntityName, query.EntityId, cancellationToken);
        IReadOnlyList<AuditLogResponse> mapped = logs.Select(AuditLogResponse.FromEntity).ToList();
        return Result.Success(mapped);
    }
}
