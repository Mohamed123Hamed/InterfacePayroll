using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Application.Employees;
using Domain.Users;
using SharedKernel;

namespace Application.Audit;

public sealed class GetAuditLogsQueryHandler(
    IAuditLogRepository auditLogRepository,
    ICurrentUser currentUser) : IQueryHandler<GetAuditLogsQuery, PagedResult<AuditLogResponse>>
{
    public async Task<Result<PagedResult<AuditLogResponse>>> Handle(
        GetAuditLogsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<PagedResult<AuditLogResponse>>(AuthErrors.Forbidden);
        }

        var paged = await auditLogRepository.GetPagedAsync(
            query.Page,
            query.PageSize,
            query.EntityName,
            query.Action,
            query.Search,
            cancellationToken);

        return Result.Success(paged.Map(AuditLogResponse.FromEntity));
    }
}
