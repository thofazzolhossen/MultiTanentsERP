using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.Administration.Entities;

/// <summary>
/// A platform (host) user has <see cref="IsHost"/> = true and no TenantId.
/// A tenant user always has a TenantId.
/// </summary>
public sealed class AppUser : AuditableEntity
{
    public Guid? TenantId { get; set; }
    public Tenant? Tenant { get; set; }

    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool IsHost { get; set; }
    public string? ProfileImagePath { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }

    public ICollection<UserRole> Roles { get; set; } = new List<UserRole>();
    public ICollection<UserPermission> Permissions { get; set; } = new List<UserPermission>();
}
