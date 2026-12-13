using MultiTERP.Domain.Common;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Domain.Administration.Entities;

/// <summary>Direct, per-user CRUD grant. This is what a tenant admin edits in the matrix.</summary>
public sealed class UserPermission : AuditableEntity
{
    public Guid? TenantId { get; set; }

    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public string PageKey { get; set; } = string.Empty;
    public bool CanCreate { get; set; }
    public bool CanRead { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }

    public CrudAction ToCrudAction() =>
        CrudActionExtensions.FromFlags(CanCreate, CanRead, CanUpdate, CanDelete);
}
