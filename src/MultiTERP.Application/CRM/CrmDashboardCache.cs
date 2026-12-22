using Microsoft.Extensions.Caching.Memory;

namespace MultiTERP.Application.CRM;

/// <summary>
/// Short-lived cache for the computed CRM dashboard. The dashboard aggregates
/// every lead in the tenant; caching the result for a few seconds keeps rapid
/// page-to-page navigation instant while writes invalidate it immediately.
/// </summary>
public sealed class CrmDashboardCache
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(20);

    private readonly IMemoryCache _cache;
    private long _generation;

    public CrmDashboardCache(IMemoryCache cache)
    {
        _cache = cache;
    }

    public bool TryGet(Guid? tenantId, Guid? ownerId, out CrmDashboardDto? dashboard) =>
        _cache.TryGetValue(Key(tenantId, ownerId), out dashboard);

    public void Set(Guid? tenantId, Guid? ownerId, CrmDashboardDto dashboard) =>
        _cache.Set(Key(tenantId, ownerId), dashboard, Lifetime);

    /// <summary>Bumps the generation so the next dashboard request recomputes from live data.</summary>
    public void Invalidate() => Interlocked.Increment(ref _generation);

    private string Key(Guid? tenantId, Guid? ownerId) =>
        $"crm-dashboard:{Interlocked.Read(ref _generation)}:" +
        $"{tenantId?.ToString("N") ?? "host"}:{ownerId?.ToString("N") ?? "all"}";
}
