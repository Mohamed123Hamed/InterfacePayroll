using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Application.Employees;
using Domain.Users;
using SharedKernel;

namespace Application.Audit;

public sealed record GetAuditLogsQuery(
    int Page = 1,
    int PageSize = 15,
    string? EntityName = null,
    string? Action = null,
    string? Search = null) : IQuery<PagedResult<AuditLogResponse>>;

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

        int page = query.Page < 1 ? 1 : query.Page;
        int pageSize = query.PageSize < 1 ? 15 : Math.Min(query.PageSize, 100);

        var paged = await auditLogRepository.GetPagedAsync(
            page,
            pageSize,
            query.EntityName,
            query.Action,
            query.Search,
            cancellationToken);

        var mapped = paged.Items.Select(AuditLogResponse.FromEntity).ToList();
        return Result.Success(new PagedResult<AuditLogResponse>(mapped, paged.Page, paged.PageSize, paged.TotalCount));
    }
}

public sealed record GetEntityAuditLogsQuery(
    string EntityName,
    Guid EntityId) : IQuery<IReadOnlyList<AuditLogResponse>>;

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
