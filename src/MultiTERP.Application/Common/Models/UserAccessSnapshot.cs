using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Common.Models;

/// <summary>
/// Effective access snapshot for one user. Cached per request by the permission service.
/// </summary>
public sealed class UserAccessSnapshot
{
    private readonly IReadOnlyDictionary<string, bool> _modules;
    private readonly IReadOnlyDictionary<string, CrudAction> _pages;

    public UserAccessSnapshot(
        bool isAuthenticated,
        bool isHost,
        Guid? tenantId,
        string? tenantSlug,
        IReadOnlyDictionary<string, bool>? modules = null,
        IReadOnlyDictionary<string, CrudAction>? pages = null,
        bool isTenantAdmin = false)
    {
        IsAuthenticated = isAuthenticated;
        IsHost = isHost;
        TenantId = tenantId;
        TenantSlug = tenantSlug;
        IsTenantAdmin = isTenantAdmin;
        _modules = modules ?? new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        _pages = pages ?? new Dictionary<string, CrudAction>(StringComparer.OrdinalIgnoreCase);
    }

    public bool IsAuthenticated { get; }
    public bool IsHost { get; }
    public bool IsTenantAdmin { get; }
    public Guid? TenantId { get; }
    public string? TenantSlug { get; }

    public IReadOnlyDictionary<string, bool> Modules => _modules;
    public IReadOnlyDictionary<string, CrudAction> Pages => _pages;

    public static UserAccessSnapshot Anonymous { get; } =
        new(false, false, null, null);

    public bool IsModuleEnabled(string moduleKey) =>
        _modules.TryGetValue(moduleKey, out var enabled) && enabled;

    public CrudAction PermissionFor(string pageKey) =>
        _pages.TryGetValue(pageKey, out var action) ? action : CrudAction.None;

    public bool Can(string pageKey, CrudAction action) =>
        PermissionFor(pageKey).Has(action);
}
