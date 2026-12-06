using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Utilities;

namespace MultiTERP.Infrastructure.Repositories;

public sealed class TenantStore : ITenantStore
{
    private readonly IApplicationDbContext _db;

    public TenantStore(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<TenantInfo?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId && !t.IsDeleted, cancellationToken);

        return tenant is null
            ? null
            : new TenantInfo(tenant.Id, tenant.Name, tenant.Slug, tenant.IsActive);
    }

    public async Task<TenantInfo?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalized = slug.ToSlug();
        var tenant = await _db.Tenants
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Slug == normalized && !t.IsDeleted, cancellationToken);

        return tenant is null
            ? null
            : new TenantInfo(tenant.Id, tenant.Name, tenant.Slug, tenant.IsActive);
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
