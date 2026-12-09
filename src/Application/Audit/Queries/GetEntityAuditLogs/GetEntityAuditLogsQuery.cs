using Application.Abstractions.Messaging;
using Application.Employees;

namespace Application.Audit;

public sealed record GetEntityAuditLogsQuery(
    string EntityName,
    Guid EntityId) : IQuery<IReadOnlyList<AuditLogResponse>>;
