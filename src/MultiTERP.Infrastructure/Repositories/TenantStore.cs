using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Security;
using MultiTERP.Shared.Utilities;

namespace MultiTERP.Infrastructure.Repositories;

public sealed class TenantStore : ITenantStore
{
    private readonly IApplicationDbContext _db;
    private readonly PermissionCache? _cache;

    public TenantStore(IApplicationDbContext db, PermissionCache? cache = null)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<TenantInfo?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        if (_cache is not null && _cache.TryGetTenantById(tenantId, out var cached) && cached is not null)
        {
            return cached;
        }

        var tenant = await _db.Tenants
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId && !t.IsDeleted, cancellationToken);

        if (tenant is null)
        {
            return null;
        }

        var info = new TenantInfo(tenant.Id, tenant.Name, tenant.Slug, tenant.IsActive);
        _cache?.SetTenant(info);
        return info;
    }

    public async Task<TenantInfo?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalized = slug.ToSlug();

        if (_cache is not null && _cache.TryGetTenantBySlug(normalized, out var cached) && cached is not null)
        {
            return cached;
        }

        var tenant = await _db.Tenants
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Slug == normalized && !t.IsDeleted, cancellationToken);

        if (tenant is null)
        {
            return null;
        }

        var info = new TenantInfo(tenant.Id, tenant.Name, tenant.Slug, tenant.IsActive);
        _cache?.SetTenant(info);
        return info;
    }

    public async Task<IReadOnlyList<TenantInfo>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var tenants = await _db.Tenants
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(t => !t.IsDeleted)
            .OrderBy(t => t.Name)
            .Select(t => new TenantInfo(t.Id, t.Name, t.Slug, t.IsActive))
            .ToListAsync(cancellationToken);

        return tenants;
    }
}
