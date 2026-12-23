using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Administration.DTOs;
using MultiTERP.Application.Administration.Interfaces;
using MultiTERP.Application.Administration.Mappings;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Security;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Shared.Constants;
using MultiTERP.Shared.Modules;
using MultiTERP.Shared.Utilities;

namespace MultiTERP.Application.Administration.Services;

public sealed class TenantManagementService : ITenantManagementService
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditService _audit;
    private readonly IDateTimeProvider _clock;
    private readonly PermissionCache? _cache;

    public TenantManagementService(
        IApplicationDbContext db,
        IPasswordHasher passwordHasher,
        IAuditService audit,
        IDateTimeProvider clock,
        PermissionCache? cache = null)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _audit = audit;
        _clock = clock;
        _cache = cache;
    }

    public async Task<IReadOnlyList<TenantDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var tenants = await _db.Tenants
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(t => !t.IsDeleted)
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);

        var counts = await _db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => !u.IsDeleted && u.TenantId != null)
            .GroupBy(u => u.TenantId!.Value)
            .Select(g => new { TenantId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TenantId, x => x.Count, cancellationToken);

        return tenants
            .Select(t => t.ToDto(counts.GetValueOrDefault(t.Id)))
            .ToList();
    }

    public async Task<TenantDto?> GetAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId && !t.IsDeleted, cancellationToken);

        if (tenant is null)
        {
            return null;
        }

        var userCount = await _db.Users
            .IgnoreQueryFilters()
            .CountAsync(u => u.TenantId == tenantId && !u.IsDeleted, cancellationToken);

        return tenant.ToDto(userCount);
    }

    public async Task<string?> GetTenantLogoPathAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        if (_cache is not null && _cache.TryGetTenantLogoPath(tenantId, out var cachedPath))
        {
            return cachedPath;
        }

        var path = await _db.Tenants
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(t => t.Id == tenantId && !t.IsDeleted)
            .Select(t => t.LogoPath)
            .FirstOrDefaultAsync(cancellationToken);

        _cache?.SetTenantLogoPath(tenantId, path);
        return path;
    }

    public async Task<TenantDto> CreateAsync(
        CreateTenantRequest request,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var slug = request.Slug.ToSlug();
        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new ValidationAppException("Tenant code is required.");
        }

        var slugExists = await _db.Tenants
            .IgnoreQueryFilters()
            .AnyAsync(t => t.Slug == slug && !t.IsDeleted, cancellationToken);

        if (slugExists)
        {
            throw new ValidationAppException($"Tenant code '{slug}' is already in use.");
        }

        var email = request.AdminEmail.NormalizeEmail();
        var hostEmailConflict = await _db.Users
            .IgnoreQueryFilters()
            .AnyAsync(u => u.NormalizedEmail == email && u.TenantId == null && !u.IsDeleted, cancellationToken);

        if (hostEmailConflict)
        {
            throw new ValidationAppException("That e-mail is already used by a host user.");
        }

        var now = _clock.UtcNow;
        var tenant = new Tenant
        {
            Name = request.Name.Trim(),
            Slug = slug,
            Plan = request.Plan,
            IsActive = true,
            LogoPath = request.LogoPath
        };

        var selectedModules = new HashSet<string>(
            request.EnabledModules.Where(moduleKey => ModuleCatalog.TenantModules.Any(m =>
                string.Equals(m.Key, moduleKey, StringComparison.OrdinalIgnoreCase))),
            StringComparer.OrdinalIgnoreCase);

        foreach (var module in ModuleCatalog.TenantModules)
        {
            var enabled = selectedModules.Contains(module.Key);
            tenant.Modules.Add(new TenantModule
            {
                TenantId = tenant.Id,
                ModuleKey = module.Key,
                IsEnabled = enabled,
                EnabledAtUtc = enabled ? now : null
            });

            foreach (var page in module.Pages)
            {
                tenant.Pages.Add(new TenantPage
                {
                    TenantId = tenant.Id,
                    ModuleKey = module.Key,
                    PageKey = page.Key,
                    IsEnabled = enabled,
                    EnabledAtUtc = enabled ? now : null
                });
            }
        }

        var adminRole = new AppRole
        {
            TenantId = tenant.Id,
            Name = SystemRoleNames.TenantAdmin,
            NormalizedName = SystemRoleNames.TenantAdmin.ToUpperInvariant(),
            Description = "Full access to every page the host has enabled for this tenant.",
            IsSystem = true
        };

        var userRole = new AppRole
        {
            TenantId = tenant.Id,
            Name = SystemRoleNames.TenantUser,
            NormalizedName = SystemRoleNames.TenantUser.ToUpperInvariant(),
            Description = "Standard tenant user. Permissions are granted per user.",
            IsSystem = true
        };

        var admin = new AppUser
        {
            TenantId = tenant.Id,
            Email = request.AdminEmail.Trim(),
            NormalizedEmail = email,
            DisplayName = request.AdminDisplayName.Trim(),
            PasswordHash = _passwordHasher.Hash(request.AdminPassword),
            IsHost = false,
            IsActive = true,
            ProfileImagePath = request.AdminProfileImagePath
        };

        _db.Tenants.Add(tenant);
        _db.Roles.AddRange(adminRole, userRole);
        _db.Users.Add(admin);
        _db.UserRoles.Add(new UserRole
        {
            UserId = admin.Id,
            RoleId = adminRole.Id,
            TenantId = tenant.Id
        });

        await _audit.LogAsync(actorId, tenant.Id, "TenantCreated", nameof(Tenant), tenant.Id.ToString(),
            $"Tenant '{tenant.Name}' created with modules: {string.Join(", ", selectedModules)}.", cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return tenant.ToDto(1);
    }

    public async Task<TenantDto> UpdateAsync(
        UpdateTenantRequest request,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == request.Id && !t.IsDeleted, cancellationToken)
            ?? throw new NotFoundException(nameof(Tenant), request.Id);

        var slug = request.Slug.ToSlug();
        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new ValidationAppException("Tenant code is required.");
        }

        var slugExists = await _db.Tenants
            .IgnoreQueryFilters()
            .AnyAsync(t => t.Id != tenant.Id && t.Slug == slug && !t.IsDeleted, cancellationToken);

        if (slugExists)
        {
            throw new ValidationAppException($"Tenant code '{slug}' is already in use.");
        }

        tenant.Name = request.Name.Trim();
        tenant.Slug = slug;
        tenant.Plan = request.Plan;
        if (!string.IsNullOrWhiteSpace(request.LogoPath))
        {
            tenant.LogoPath = request.LogoPath;
        }

        await _audit.LogAsync(actorId, tenant.Id, "TenantUpdated", nameof(Tenant), tenant.Id.ToString(),
            $"Tenant '{tenant.Name}' updated.", cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        _cache?.InvalidateAll();

        var userCount = await _db.Users
            .IgnoreQueryFilters()
            .CountAsync(u => u.TenantId == tenant.Id && !u.IsDeleted, cancellationToken);

        return tenant.ToDto(userCount);
    }

    public async Task SetActiveAsync(
        Guid tenantId,
        bool isActive,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == tenantId && !t.IsDeleted, cancellationToken)
            ?? throw new NotFoundException(nameof(Tenant), tenantId);

        tenant.IsActive = isActive;

        await _audit.LogAsync(actorId, tenant.Id, isActive ? "TenantActivated" : "TenantSuspended",
            nameof(Tenant), tenant.Id.ToString(), null, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        _cache?.InvalidateAll();
    }

    public async Task<TenantAccessDto> GetAccessAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId && !t.IsDeleted, cancellationToken)
            ?? throw new NotFoundException(nameof(Tenant), tenantId);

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

        var modules = ModuleCatalog.TenantModules.Select(module =>
        {
            var moduleEnabled = moduleRows
                .FirstOrDefault(m => string.Equals(m.ModuleKey, module.Key, StringComparison.OrdinalIgnoreCase))
                ?.IsEnabled ?? false;

            var pages = module.Pages.Select(page =>
            {
                var pageEnabled = pageRows
                    .FirstOrDefault(p => string.Equals(p.PageKey, page.Key, StringComparison.OrdinalIgnoreCase))
                    ?.IsEnabled ?? false;

                return new PageAccessDto(page.Key, page.Name, page.Route, page.Description, page.Section,
                    page.Subsection, moduleEnabled && pageEnabled);
            }).ToList();

            return new ModuleAccessDto(module.Key, module.Name, module.Description, module.Icon,
                moduleEnabled, pages);
        }).ToList();

        return new TenantAccessDto(tenant.Id, tenant.Name, tenant.Slug, tenant.IsActive, modules);
    }

    public async Task SaveAccessAsync(
        SaveTenantAccessRequest request,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == request.TenantId && !t.IsDeleted, cancellationToken)
            ?? throw new NotFoundException(nameof(Tenant), request.TenantId);

        var enabledModules = new HashSet<string>(request.EnabledModules, StringComparer.OrdinalIgnoreCase);
        var enabledPages = new HashSet<string>(request.EnabledPages, StringComparer.OrdinalIgnoreCase);
        var now = _clock.UtcNow;

        var moduleRows = await _db.TenantModules
            .IgnoreQueryFilters()
            .Where(m => m.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);

        var pageRows = await _db.TenantPages
            .IgnoreQueryFilters()
            .Where(p => p.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);

        var enabledModuleKeys = new List<string>();

        foreach (var module in ModuleCatalog.TenantModules)
        {
            var moduleEnabled = enabledModules.Contains(module.Key);
            if (moduleEnabled)
            {
                enabledModuleKeys.Add(module.Key);
            }

            var moduleRow = moduleRows.FirstOrDefault(m =>
                string.Equals(m.ModuleKey, module.Key, StringComparison.OrdinalIgnoreCase));

            if (moduleRow is null)
            {
                moduleRow = new TenantModule { TenantId = tenant.Id, ModuleKey = module.Key };
                _db.TenantModules.Add(moduleRow);
            }

            moduleRow.IsEnabled = moduleEnabled;
            moduleRow.EnabledAtUtc = moduleEnabled ? now : null;

            foreach (var page in module.Pages)
            {
                var pageEnabled = moduleEnabled && enabledPages.Contains(page.Key);
                var pageRow = pageRows.FirstOrDefault(p =>
                    string.Equals(p.PageKey, page.Key, StringComparison.OrdinalIgnoreCase));

                if (pageRow is null)
                {
                    pageRow = new TenantPage
                    {
                        TenantId = tenant.Id,
                        ModuleKey = module.Key,
                        PageKey = page.Key
                    };
                    _db.TenantPages.Add(pageRow);
                }

                pageRow.IsEnabled = pageEnabled;
                pageRow.EnabledAtUtc = pageEnabled ? now : null;
            }
        }

        await _audit.LogAsync(actorId, tenant.Id, "TenantAccessChanged", nameof(Tenant), tenant.Id.ToString(),
            $"Enabled modules: {string.Join(", ", enabledModuleKeys)}", cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        _cache?.InvalidateAll();
    }

    public async Task ApplyModuleToAllTenantsAsync(
        string moduleKey,
        bool enabled,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var module = ModuleCatalog.TenantModules.FirstOrDefault(m =>
            string.Equals(m.Key, moduleKey, StringComparison.OrdinalIgnoreCase))
            ?? throw new ValidationAppException($"Unknown module '{moduleKey}'.");

        var tenants = await _db.Tenants
            .IgnoreQueryFilters()
            .Where(t => !t.IsDeleted && t.IsActive)
            .ToListAsync(cancellationToken);

        var now = _clock.UtcNow;
        var tenantIds = tenants.Select(t => t.Id).ToList();

        var moduleRows = await _db.TenantModules
            .IgnoreQueryFilters()
            .Where(m => tenantIds.Contains(m.TenantId) &&
                        m.ModuleKey == module.Key)
            .ToListAsync(cancellationToken);

        var pageRows = await _db.TenantPages
            .IgnoreQueryFilters()
            .Where(p => tenantIds.Contains(p.TenantId) &&
                        p.ModuleKey == module.Key)
            .ToListAsync(cancellationToken);

        foreach (var tenant in tenants)
        {
            var moduleRow = moduleRows.FirstOrDefault(m => m.TenantId == tenant.Id);
            if (moduleRow is null)
            {
                moduleRow = new TenantModule { TenantId = tenant.Id, ModuleKey = module.Key };
                _db.TenantModules.Add(moduleRow);
            }

            moduleRow.IsEnabled = enabled;
            moduleRow.EnabledAtUtc = enabled ? now : null;

            foreach (var page in module.Pages)
            {
                var pageRow = pageRows.FirstOrDefault(p =>
                    p.TenantId == tenant.Id &&
                    string.Equals(p.PageKey, page.Key, StringComparison.OrdinalIgnoreCase));

                if (pageRow is null)
                {
                    pageRow = new TenantPage
                    {
                        TenantId = tenant.Id,
                        ModuleKey = module.Key,
                        PageKey = page.Key
                    };
                    _db.TenantPages.Add(pageRow);
                }

                pageRow.IsEnabled = enabled;
                pageRow.EnabledAtUtc = enabled ? now : null;
            }
        }

        await _audit.LogAsync(actorId, null, enabled ? "ModuleEnabledForAllTenants" : "ModuleDisabledForAllTenants",
            nameof(TenantModule), module.Key, $"{tenants.Count} tenant(s) updated.", cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        _cache?.InvalidateAll();
    }
}
