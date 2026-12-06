namespace MultiTERP.Shared.Enums;

/// <summary>
/// CRUD flags used by both the host (tenant module/page grants) and tenant (user grants).
/// </summary>
[Flags]
public enum CrudAction
{
    None = 0,
    Create = 1,
    Read = 2,
    Update = 4,
    Delete = 8,
    Full = Create | Read | Update | Delete
}

public static class CrudActionExtensions
{
    public static bool Has(this CrudAction value, CrudAction flag)
    {
        if (flag == CrudAction.None)
        {
            return value == CrudAction.None;
        }

        return (value & flag) == flag;
    }

    public static CrudAction FromFlags(bool canCreate, bool canRead, bool canUpdate, bool canDelete)
    {
        var result = CrudAction.None;
        if (canCreate) result |= CrudAction.Create;
        if (canRead) result |= CrudAction.Read;
        if (canUpdate) result |= CrudAction.Update;
        if (canDelete) result |= CrudAction.Delete;
        return result;
    }

    public static bool CanCreate(this CrudAction value) => value.Has(CrudAction.Create);
    public static bool CanRead(this CrudAction value) => value.Has(CrudAction.Read);
    public static bool CanUpdate(this CrudAction value) => value.Has(CrudAction.Update);
    public static bool CanDelete(this CrudAction value) => value.Has(CrudAction.Delete);

    /// <summary>Short representation such as "CR-D".</summary>
    public static string ToShortString(this CrudAction value)
    {
        Span<char> chars = stackalloc char[4];
        chars[0] = value.CanCreate() ? 'C' : '-';
        chars[1] = value.CanRead() ? 'R' : '-';
        chars[2] = value.CanUpdate() ? 'U' : '-';
        chars[3] = value.CanDelete() ? 'D' : '-';
        return new string(chars);
    }
}
