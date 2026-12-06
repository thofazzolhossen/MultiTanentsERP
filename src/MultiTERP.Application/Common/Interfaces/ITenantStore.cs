namespace MultiTERP.Application.Common.Interfaces;

public sealed record TenantInfo(Guid Id, string Name, string Slug, bool IsActive);

public interface ITenantStore
{
    Task<TenantInfo?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<TenantInfo?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TenantInfo>> GetAllAsync(CancellationToken cancellationToken = default);
}
