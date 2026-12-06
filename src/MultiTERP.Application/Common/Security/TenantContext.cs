using MultiTERP.Application.Common.Interfaces;

namespace MultiTERP.Application.Common.Security;

/// <summary>
/// Scoped, mutable tenant context. The tenant resolution middleware writes it;
/// the DbContext reads it for global filters.
/// </summary>
public sealed class TenantContext : ITenantContext, ITenantContextSetter
{
    public Guid? TenantId { get; private set; }
    public string? TenantSlug { get; private set; }
    public bool IsHost { get; private set; }
    public bool HasTenant => TenantId.HasValue;

    public void SetTenant(Guid tenantId, string? slug)
    {
        TenantId = tenantId;
        TenantSlug = slug;
        IsHost = false;
    }

    public void SetHost()
    {
        TenantId = null;
        TenantSlug = null;
        IsHost = true;
    }

    public void Clear()
    {
        TenantId = null;
        TenantSlug = null;
        IsHost = false;
    }
}
