using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.Administration.Entities;

/// <summary>
/// Host grant: which modules a tenant may use.
/// </summary>
public sealed class TenantModule : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;

    public string ModuleKey { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public DateTime? EnabledAtUtc { get; set; }
}
