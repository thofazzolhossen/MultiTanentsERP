using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.Administration.Entities;

public sealed class AuditLog : AuditableEntity
{
    public Guid? TenantId { get; set; }
    public Guid? UserId { get; set; }
    public string UserName { get; set; } = "system";
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime TimestampUtc { get; set; }
}
