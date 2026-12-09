using Application.Abstractions.Messaging;

namespace Application.Employees.Queries.Metadata;

public sealed record GetEmployeeAuditLogsQuery(Guid EmployeeId) : IQuery<IReadOnlyList<AuditLogResponse>>;
