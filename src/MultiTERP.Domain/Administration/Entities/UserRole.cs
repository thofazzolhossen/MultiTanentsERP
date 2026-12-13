using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.Administration.Entities;

public sealed class UserRole : AuditableEntity
{
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public Guid RoleId { get; set; }
    public AppRole Role { get; set; } = null!;

    /// <summary>Null for host users, otherwise the tenant that owns the assignment.</summary>
    public Guid? TenantId { get; set; }
}
