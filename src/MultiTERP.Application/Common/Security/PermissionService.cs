using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Models;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Shared.Constants;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;

namespace MultiTERP.Application.Common.Security;

/// <summary>
/// Resolves effective access. This is the heart of the two-level permission model:
/// 1. Host grants a tenant a set of modules/pages (TenantModule + TenantPage).
/// 2. Tenant admin grants a user CRUD flags per page (UserPermission + role permissions).
/// A permission is only effective when the page is host-enabled for the tenant.
/// </summary>
public sealed class PermissionService : IPermissionService
{
    private readonly IApplicationDbContext _db;
    private readonly PermissionCache? _sharedCache;
    private readonly Dictionary<Guid, UserAccessSnapshot> _cache = new();

    public PermissionService(IApplicationDbContext db, PermissionCache? sharedCache = null)
    {
        _db = db;
        _sharedCache = sharedCache;
    }

    public async Task<UserAccessSnapshot> GetSnapshotAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(userId, out var cached))
        {
            return cached;
        }

        if (_sharedCache is not null && _sharedCache.TryGetSnapshot(userId, out var shared) && shared is not null)
        {
            return _cache[userId] = shared;
        }

        var snapshot = await LoadSnapshotAsync(userId, cancellationToken);
        _cache[userId] = snapshot;
        _sharedCache?.SetSnapshot(userId, snapshot);
        return snapshot;
    }

    private async Task<UserAccessSnapshot> LoadSnapshotAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return _cache[userId] = UserAccessSnapshot.Anonymous;
        }

        if (user.IsHost)
        {
            var hostModules = ModuleCatalog.HostModules
                .ToDictionary(m => m.Key, _ => true, StringComparer.OrdinalIgnoreCase);
            var hostPages = ModuleCatalog.HostModules
                .SelectMany(m => m.Pages)
                .ToDictionary(p => p.Key, _ => CrudAction.Full, StringComparer.OrdinalIgnoreCase);

            return _cache[userId] = new UserAccessSnapshot(
                isAuthenticated: true,
                isHost: true,
                tenantId: null,
                tenantSlug: null,
                modules: hostModules,
                pages: hostPages);
        }

        if (user.TenantId is not Guid tenantId)
        {
            return _cache[userId] = new UserAccessSnapshot(true, false, null, null);
        }

        var tenant = await _db.Tenants
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId && !t.IsDeleted, cancellationToken);

        if (tenant is null || !tenant.IsActive)
        {
            return _cache[userId] = new UserAccessSnapshot(true, false, tenantId, tenant?.Slug);
        }

        var moduleRows = await _db.TenantModules
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(m => m.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var pageRows = await _db.TenantPages
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var enabledModules = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (var module in ModuleCatalog.TenantModules)
        {
            var row = moduleRows.FirstOrDefault(m =>
                string.Equals(m.ModuleKey, module.Key, StringComparison.OrdinalIgnoreCase));
            enabledModules[module.Key] = row?.IsEnabled ?? false;
        }

        var enabledPages = new HashSet<string>(
            pageRows
                .Where(p => p.IsEnabled && enabledModules.TryGetValue(p.ModuleKey, out var on) && on)
                .Select(p => p.PageKey),
            StringComparer.OrdinalIgnoreCase);

        var userRoleIds = await _db.UserRoles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .Select(r => r.RoleId)
            .ToListAsync(cancellationToken);

        var roles = await _db.Roles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => userRoleIds.Contains(r.Id) && !r.IsDeleted)
            .ToListAsync(cancellationToken);

        var isTenantAdmin = roles.Any(r =>
            string.Equals(r.Name, SystemRoleNames.TenantAdmin, StringComparison.OrdinalIgnoreCase));

        var rolePermissions = await _db.RolePermissions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => userRoleIds.Contains(p.RoleId))
            .ToListAsync(cancellationToken);

        var directPermissions = await _db.UserPermissions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .ToListAsync(cancellationToken);

        var roleFlags = rolePermissions
            .GroupBy(p => p.PageKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.Aggregate(CrudAction.None, (acc, p) => acc | p.ToCrudAction()),
                StringComparer.OrdinalIgnoreCase);

        var directFlags = directPermissions
            .GroupBy(p => p.PageKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.Aggregate(CrudAction.None, (acc, p) => acc | p.ToCrudAction()),
                StringComparer.OrdinalIgnoreCase);

        var pageFlags = new Dictionary<string, CrudAction>(StringComparer.OrdinalIgnoreCase);
        foreach (var page in ModuleCatalog.TenantPages)
        {
            if (!enabledPages.Contains(page.Key))
            {
                pageFlags[page.Key] = CrudAction.None;
                continue;
            }

            if (isTenantAdmin)
            {
                pageFlags[page.Key] = CrudAction.Full;
                continue;
            }

            if (page.AdminOnly)
            {
                pageFlags[page.Key] = CrudAction.None;
                continue;
            }

            var flags = CrudAction.None;
            if (roleFlags.TryGetValue(page.Key, out var roleFlag)) flags |= roleFlag;
            if (directFlags.TryGetValue(page.Key, out var directFlag)) flags |= directFlag;
            pageFlags[page.Key] = flags;
        }

        return _cache[userId] = new UserAccessSnapshot(
            isAuthenticated: true,
            isHost: false,
            tenantId: tenantId,
            tenantSlug: tenant.Slug,
            modules: enabledModules,
            pages: pageFlags,
            isTenantAdmin: isTenantAdmin);
    }

    public async Task<bool> HasPermissionAsync(
        Guid userId,
        string pageKey,
        CrudAction action,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await GetSnapshotAsync(userId, cancellationToken);
        return snapshot.Can(pageKey, action);
    }

    public async Task<bool> IsModuleEnabledAsync(
        Guid userId,
        string moduleKey,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await GetSnapshotAsync(userId, cancellationToken);

        if (snapshot.IsHost)
        {
            return ModuleCatalog.HostModules.Any(m =>
                string.Equals(m.Key, moduleKey, StringComparison.OrdinalIgnoreCase));
        }

        return snapshot.IsModuleEnabled(moduleKey);
    }
}
