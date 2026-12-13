using MultiTERP.Domain.Common;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Domain.Administration.Entities;

/// <summary>CRUD grant attached to a role. Tenant admins edit these; user grants win by union.</summary>
public sealed class RolePermission : AuditableEntity
{
    public Guid? TenantId { get; set; }

    public Guid RoleId { get; set; }
    public AppRole Role { get; set; } = null!;

    public string PageKey { get; set; } = string.Empty;
    public bool CanCreate { get; set; }
    public bool CanRead { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }

    public CrudAction ToCrudAction() =>
        CrudActionExtensions.FromFlags(CanCreate, CanRead, CanUpdate, CanDelete);
}
