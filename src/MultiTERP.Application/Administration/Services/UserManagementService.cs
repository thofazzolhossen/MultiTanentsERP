using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Administration.DTOs;
using MultiTERP.Application.Administration.Interfaces;
using MultiTERP.Application.Administration.Mappings;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Models;
using MultiTERP.Application.Common.Security;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Shared.Constants;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Shared.Utilities;

namespace MultiTERP.Application.Administration.Services;

public sealed class UserManagementService : IUserManagementService
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IPermissionService _permissions;
    private readonly IAuditService _audit;
    private readonly PermissionCache? _cache;

    public UserManagementService(
        IApplicationDbContext db,
        IPasswordHasher passwordHasher,
        IPermissionService permissions,
        IAuditService audit,
        PermissionCache? cache = null)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _permissions = permissions;
        _audit = audit;
        _cache = cache;
    }

    public async Task<IReadOnlyList<UserDto>> GetUsersAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var users = await _db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => u.TenantId == tenantId && !u.IsDeleted)
            .OrderByDescending(u => u.IsActive)
            .ThenBy(u => u.DisplayName)
            .ToListAsync(cancellationToken);

        var userIds = users.Select(u => u.Id).ToList();

        var roleLinks = await _db.UserRoles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(ur => userIds.Contains(ur.UserId))
            .ToListAsync(cancellationToken);

        var roleIds = roleLinks.Select(r => r.RoleId).Distinct().ToList();

        var roles = await _db.Roles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => roleIds.Contains(r.Id) && !r.IsDeleted)
            .ToDictionaryAsync(r => r.Id, r => r.Name, cancellationToken);

        var rolesByUser = roleLinks
            .GroupBy(r => r.UserId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<string>)g
                    .Select(r => roles.GetValueOrDefault(r.RoleId))
                    .Where(n => n is not null)
                    .Select(n => n!)
                    .ToList());

        return users
            .Select(u => u.ToDto(rolesByUser.GetValueOrDefault(u.Id) ?? []))
            .ToList();
    }

    public async Task<UserDto?> GetUserAsync(
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId && !u.IsDeleted, cancellationToken);

        if (user is null)
        {
            return null;
        }

        var roleIds = await _db.UserRoles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(ur => ur.UserId == user.Id)
            .Select(ur => ur.RoleId)
            .ToListAsync(cancellationToken);

        var roles = await _db.Roles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => roleIds.Contains(r.Id) && !r.IsDeleted)
            .Select(r => r.Name)
            .ToListAsync(cancellationToken);

        return user.ToDto(roles);
    }

    public async Task<string?> GetUserProfileImagePathAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (_cache is not null && _cache.TryGetProfileImagePath(userId, out var cachedPath))
        {
            return cachedPath;
        }

        var path = await _db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => u.Id == userId && !u.IsDeleted)
            .Select(u => u.ProfileImagePath)
            .FirstOrDefaultAsync(cancellationToken);

        _cache?.SetProfileImagePath(userId, path);
        return path;
    }

    public async Task<UserDto> CreateUserAsync(
        Guid tenantId,
        CreateTenantUserRequest request,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == tenantId && !t.IsDeleted, cancellationToken)
            ?? throw new NotFoundException(nameof(Tenant), tenantId);

        var email = request.Email.NormalizeEmail();
        var duplicate = await _db.Users
            .IgnoreQueryFilters()
            .AnyAsync(u => u.TenantId == tenantId && u.NormalizedEmail == email && !u.IsDeleted, cancellationToken);

        if (duplicate)
        {
            throw new ValidationAppException("A user with that e-mail already exists in this tenant.");
        }

        var roleName = request.IsTenantAdmin ? SystemRoleNames.TenantAdmin : SystemRoleNames.TenantUser;
        var role = await _db.Roles
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.TenantId == tenantId &&
                                      r.Name == roleName &&
                                      !r.IsDeleted, cancellationToken);

        if (role is null)
        {
            role = new AppRole
            {
                TenantId = tenantId,
                Name = roleName,
                NormalizedName = roleName.ToUpperInvariant(),
                Description = request.IsTenantAdmin
                    ? "Full access to every page the host has enabled for this tenant."
                    : "Standard tenant user. Permissions are granted per user.",
                IsSystem = true
            };
            _db.Roles.Add(role);
        }

        var user = new AppUser
        {
            TenantId = tenantId,
            Email = request.Email.Trim(),
            NormalizedEmail = email,
            DisplayName = request.DisplayName.Trim(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            IsHost = false,
            IsActive = true,
            ProfileImagePath = request.ProfileImagePath
        };

        _db.Users.Add(user);
        _db.UserRoles.Add(new UserRole
        {
            UserId = user.Id,
            RoleId = role.Id,
            TenantId = tenantId
        });

        await _audit.LogAsync(actorId, tenantId, "UserCreated", nameof(AppUser), user.Id.ToString(),
            $"Role: {roleName}", cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return user.ToDto([roleName]);
    }

    public async Task<UserDto> UpdateUserAsync(
        Guid tenantId,
        UpdateTenantUserRequest request,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == request.Id && u.TenantId == tenantId && !u.IsDeleted, cancellationToken)
            ?? throw new NotFoundException(nameof(AppUser), request.Id);

        var email = request.Email.NormalizeEmail();
        var duplicate = await _db.Users
            .IgnoreQueryFilters()
            .AnyAsync(u => u.Id != user.Id &&
                           u.TenantId == tenantId &&
                           u.NormalizedEmail == email &&
                           !u.IsDeleted, cancellationToken);

        if (duplicate)
        {
            throw new ValidationAppException("A user with that e-mail already exists in this tenant.");
        }

        var roleName = request.IsTenantAdmin ? SystemRoleNames.TenantAdmin : SystemRoleNames.TenantUser;
        var role = await _db.Roles
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.TenantId == tenantId &&
                                      r.Name == roleName &&
                                      !r.IsDeleted, cancellationToken);

        if (role is null)
        {
            role = new AppRole
            {
                TenantId = tenantId,
                Name = roleName,
                NormalizedName = roleName.ToUpperInvariant(),
                Description = request.IsTenantAdmin
                    ? "Full access to every page the host has enabled for this tenant."
                    : "Standard tenant user. Permissions are granted per user.",
                IsSystem = true
            };
            _db.Roles.Add(role);
        }

        user.Email = request.Email.Trim();
        user.NormalizedEmail = email;
        user.DisplayName = request.DisplayName.Trim();
        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            user.PasswordHash = _passwordHasher.Hash(request.Password);
        }

        if (!string.IsNullOrWhiteSpace(request.ProfileImagePath))
        {
            user.ProfileImagePath = request.ProfileImagePath;
        }

        // Reuse/restore the role link when possible so soft-deleted rows do not
        // conflict with the unique (UserId, RoleId) index.
        var links = await _db.UserRoles
            .IgnoreQueryFilters()
            .Where(ur => ur.UserId == user.Id)
            .ToListAsync(cancellationToken);

        var targetLink = links.FirstOrDefault(l => l.RoleId == role.Id);
        if (targetLink is not null)
        {
            if (targetLink.IsDeleted)
            {
                targetLink.IsDeleted = false;
                targetLink.DeletionTime = null;
                targetLink.DeleterId = null;
            }

            targetLink.TenantId = tenantId;
        }
        else
        {
            _db.UserRoles.Add(new UserRole
            {
                UserId = user.Id,
                RoleId = role.Id,
                TenantId = tenantId
            });
        }

        foreach (var link in links.Where(l => l.RoleId != role.Id && !l.IsDeleted))
        {
            _db.UserRoles.Remove(link);
        }

        await _audit.LogAsync(actorId, tenantId, "UserUpdated", nameof(AppUser), user.Id.ToString(),
            $"Role: {roleName}", cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        _cache?.InvalidateUser(user.Id);

        return user.ToDto([roleName]);
    }

    public async Task SetActiveAsync(
        Guid tenantId,
        Guid userId,
        bool isActive,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId && !u.IsDeleted, cancellationToken)
            ?? throw new NotFoundException(nameof(AppUser), userId);

        user.IsActive = isActive;

        await _audit.LogAsync(actorId, tenantId, isActive ? "UserActivated" : "UserDeactivated",
            nameof(AppUser), user.Id.ToString(), null, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        _cache?.InvalidateUser(user.Id);
    }

    public async Task DeleteUserAsync(
        Guid tenantId,
        Guid userId,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        if (userId == actorId)
        {
            throw new ValidationAppException("You cannot delete your own account.");
        }

        var user = await _db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId && !u.IsDeleted, cancellationToken)
            ?? throw new NotFoundException(nameof(AppUser), userId);

        user.IsActive = false;
        _db.Users.Remove(user);

        await _audit.LogAsync(actorId, tenantId, "UserDeleted", nameof(AppUser), user.Id.ToString(),
            null, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        _cache?.InvalidateUser(user.Id);
    }

    public async Task<PermissionMatrixDto> GetPermissionMatrixAsync(
        Guid actorId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var actor = await _db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == actorId && !u.IsDeleted, cancellationToken)
            ?? throw new ForbiddenException();

        var user = await _db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, cancellationToken)
            ?? throw new NotFoundException(nameof(AppUser), userId);

        if (user.IsHost || user.TenantId is null)
        {
            throw new ForbiddenException("Host users are managed from the host console.");
        }

        if (!actor.IsHost && actor.TenantId != user.TenantId)
        {
            throw new ForbiddenException("You can only manage users in your own tenant.");
        }

        var tenantId = user.TenantId.Value;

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

        var enabledModules = moduleRows
            .Where(m => m.IsEnabled)
            .Select(m => m.ModuleKey)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var enabledPages = pageRows
            .Where(p => p.IsEnabled && enabledModules.Contains(p.ModuleKey))
            .Select(p => p.PageKey)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var roleIds = await _db.UserRoles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .Select(r => r.RoleId)
            .ToListAsync(cancellationToken);

        var roles = await _db.Roles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => roleIds.Contains(r.Id) && !r.IsDeleted)
            .ToListAsync(cancellationToken);

        var isTenantAdmin = roles.Any(r =>
            string.Equals(r.Name, SystemRoleNames.TenantAdmin, StringComparison.OrdinalIgnoreCase));

        var rolePermissions = await _db.RolePermissions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => roleIds.Contains(p.RoleId))
            .ToListAsync(cancellationToken);

        var inherited = rolePermissions
            .GroupBy(p => p.PageKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.Aggregate(CrudAction.None, (acc, p) => acc | p.ToCrudAction()),
                StringComparer.OrdinalIgnoreCase);

        var directPermissions = await _db.UserPermissions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .ToListAsync(cancellationToken);

        var direct = directPermissions
            .GroupBy(p => p.PageKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.Aggregate(CrudAction.None, (acc, p) => acc | p.ToCrudAction()),
                StringComparer.OrdinalIgnoreCase);

        var snapshot = await _permissions.GetSnapshotAsync(userId, cancellationToken);
        var rows = new List<PermissionRowDto>();

        foreach (var module in ModuleCatalog.TenantModules)
        {
            if (!enabledModules.Contains(module.Key))
            {
                continue;
            }

            foreach (var page in module.Pages)
            {
                if (!enabledPages.Contains(page.Key))
                {
                    continue;
                }

                rows.Add(new PermissionRowDto(
                    module.Key,
                    module.Name,
                    page.Section,
                    page.Subsection,
                    page.Key,
                    page.Name,
                    CrudPermission.From(page.AdminOnly ? CrudAction.None : direct.GetValueOrDefault(page.Key)),
                    CrudPermission.From(page.AdminOnly ? CrudAction.None : inherited.GetValueOrDefault(page.Key)),
                    CrudPermission.From(snapshot.PermissionFor(page.Key)),
                    page.AdminOnly));
            }
        }

        return new PermissionMatrixDto(
            user.Id,
            user.DisplayName,
            user.Email,
            isTenantAdmin,
            rows);
    }

    public async Task SaveUserPermissionsAsync(
        Guid actorId,
        SaveUserPermissionsRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = await _db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == actorId && !u.IsDeleted, cancellationToken)
            ?? throw new ForbiddenException();

        var user = await _db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == request.UserId && !u.IsDeleted, cancellationToken)
            ?? throw new NotFoundException(nameof(AppUser), request.UserId);

        if (user.IsHost || user.TenantId is null)
        {
            throw new ForbiddenException("Host users are managed from the host console.");
        }

        if (!actor.IsHost && actor.TenantId != user.TenantId)
        {
            throw new ForbiddenException("You can only manage users in your own tenant.");
        }

        var tenantId = user.TenantId.Value;

        var enabledPages = await _db.TenantPages
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.IsEnabled)
            .Select(p => p.PageKey)
            .ToListAsync(cancellationToken);

        var pageDefinitions = ModuleCatalog.TenantPages
            .Where(p => enabledPages.Contains(p.Key, StringComparer.OrdinalIgnoreCase))
            .ToDictionary(p => p.Key, StringComparer.OrdinalIgnoreCase);

        foreach (var row in request.Rows)
        {
            if (!pageDefinitions.ContainsKey(row.PageKey))
            {
                throw new ValidationAppException(
                    $"Page '{row.PageKey}' is not enabled for this tenant. Ask the host to enable it first.");
            }
        }

        var existing = await _db.UserPermissions
            .IgnoreQueryFilters()
            .Where(p => p.UserId == user.Id)
            .ToDictionaryAsync(p => p.PageKey, StringComparer.OrdinalIgnoreCase, cancellationToken);

        // Admin-only pages are derived from the tenant-admin role, never stored as direct grants.
        var editableRows = request.Rows
            .Where(row => !pageDefinitions[row.PageKey].AdminOnly)
            .ToList();

        foreach (var row in editableRows)
        {
            if (!existing.TryGetValue(row.PageKey, out var permission))
            {
                permission = new UserPermission
                {
                    TenantId = tenantId,
                    UserId = user.Id,
                    PageKey = row.PageKey
                };
                _db.UserPermissions.Add(permission);
            }

            permission.CanCreate = row.CanCreate;
            permission.CanRead = row.CanRead;
            permission.CanUpdate = row.CanUpdate;
            permission.CanDelete = row.CanDelete;
        }

        await _audit.LogAsync(actorId, tenantId, "UserPermissionsChanged", nameof(UserPermission), user.Id.ToString(),
            $"{editableRows.Count} page row(s) saved.", cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        _cache?.InvalidateUser(user.Id);
    }
}
