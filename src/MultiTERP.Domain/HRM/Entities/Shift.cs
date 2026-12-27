using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

public sealed partial class Shift : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
