using SharedKernel;

namespace Domain.Audit;

public sealed class AuditLog : Entity
{
    private AuditLog()
    {
    }

    public string EntityName { get; private set; } = string.Empty;
    public Guid EntityId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string PerformedBy { get; private set; } = string.Empty;
    public string Details { get; private set; } = string.Empty;

    public static AuditLog Create(
        string entityName,
        Guid entityId,
        string action,
        string performedBy,
        string details,
        DateTime utcNow)
    {
        return new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = entityName,
            EntityId = entityId,
            Action = action,
            PerformedBy = performedBy,
            Details = details,
            CreatedAtUtc = utcNow
        };
    }
}
