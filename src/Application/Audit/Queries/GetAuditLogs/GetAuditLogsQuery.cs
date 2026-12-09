using Application.Abstractions.Messaging;
using Application.Employees;
using SharedKernel;

namespace Application.Audit;

public sealed record GetAuditLogsQuery(
    int Page = 1,
    int PageSize = 15,
    string? EntityName = null,
    string? Action = null,
    string? Search = null) : IQuery<PagedResult<AuditLogResponse>>;
