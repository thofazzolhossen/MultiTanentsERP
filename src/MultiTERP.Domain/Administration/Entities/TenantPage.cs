using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.Administration.Entities;

/// <summary>
/// Host grant: which pages inside an enabled module a tenant may use.
/// A page is only effective when its parent module is also enabled.
/// </summary>
public sealed class TenantPage : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;

    public string ModuleKey { get; set; } = string.Empty;
    public string PageKey { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public DateTime? EnabledAtUtc { get; set; }
}
