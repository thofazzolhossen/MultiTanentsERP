namespace MultiTERP.Application.Common.Interfaces;

/// <summary>
/// Ambient tenant for the current request. Empty + !IsHost means "no tenant data visible".
/// </summary>
public interface ITenantContext
{
    Guid? TenantId { get; }
    string? TenantSlug { get; }
    bool IsHost { get; }
    bool HasTenant => TenantId.HasValue;
}

public interface ITenantContextSetter
{
    void SetTenant(Guid tenantId, string? slug);
    void SetHost();
    void Clear();
}
