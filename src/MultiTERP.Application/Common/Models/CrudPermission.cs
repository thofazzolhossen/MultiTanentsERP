using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Common.Models;

public sealed record CrudPermission(bool CanCreate, bool CanRead, bool CanUpdate, bool CanDelete)
{
    public static readonly CrudPermission None = new(false, false, false, false);
    public static readonly CrudPermission Full = new(true, true, true, true);

    public CrudAction ToAction() =>
        CrudActionExtensions.FromFlags(CanCreate, CanRead, CanUpdate, CanDelete);

    public static CrudPermission From(CrudAction action) =>
        new(action.CanCreate(), action.CanRead(), action.CanUpdate(), action.CanDelete());

    public CrudPermission Union(CrudPermission other) =>
        new(
            CanCreate || other.CanCreate,
            CanRead || other.CanRead,
            CanUpdate || other.CanUpdate,
            CanDelete || other.CanDelete);
}
