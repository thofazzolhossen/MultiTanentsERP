using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.Administration.Entities;

/// <summary>
/// A customer organisation. The host is not a tenant record; tenants are the
/// isolated workspaces managed from the host console.
/// </summary>
public sealed class Tenant : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public string? Plan { get; set; }
    public string? ConnectionString { get; set; }
    public DateTime? TrialEndsAtUtc { get; set; }
    public string? LogoPath { get; set; }

    public ICollection<TenantModule> Modules { get; set; } = new List<TenantModule>();
    public ICollection<TenantPage> Pages { get; set; } = new List<TenantPage>();
    public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
}
