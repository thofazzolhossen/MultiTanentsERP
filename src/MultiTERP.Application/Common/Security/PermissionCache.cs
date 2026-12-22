using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Models;

namespace MultiTERP.Application.Common.Security;

/// <summary>
/// Process-wide cache for the permission snapshot and the small pieces of
/// user/tenant metadata that the layout renders on every request. Without it
/// every page navigation re-runs the full permission query chain and the
/// profile/logo lookups before the page query even starts.
/// </summary>
public sealed class PermissionCache
{
    private static readonly TimeSpan SnapshotLifetime = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan AssetLifetime = TimeSpan.FromMinutes(5);

    private readonly IMemoryCache _cache;
    private readonly ConcurrentDictionary<Guid, long> _userGenerations = new();
    private long _globalGeneration;

    public PermissionCache(IMemoryCache cache)
    {
        _cache = cache;
    }

    public bool TryGetSnapshot(Guid userId, out UserAccessSnapshot? snapshot) =>
        _cache.TryGetValue(SnapshotKey(userId), out snapshot);

    public void SetSnapshot(Guid userId, UserAccessSnapshot snapshot) =>
        _cache.Set(SnapshotKey(userId), snapshot, SnapshotLifetime);

    public bool TryGetProfileImagePath(Guid userId, out string? path)
    {
        if (_cache.TryGetValue(ProfileImageKey(userId), out CachedText? entry) && entry is not null)
        {
            path = entry.Value;
            return true;
        }

        path = null;
        return false;
    }

    public void SetProfileImagePath(Guid userId, string? path) =>
        _cache.Set(ProfileImageKey(userId), new CachedText(path), AssetLifetime);

    public bool TryGetTenantLogoPath(Guid tenantId, out string? path)
    {
        if (_cache.TryGetValue(TenantLogoKey(tenantId), out CachedText? entry) && entry is not null)
        {
            path = entry.Value;
            return true;
        }

        path = null;
        return false;
    }

    public void SetTenantLogoPath(Guid tenantId, string? path) =>
        _cache.Set(TenantLogoKey(tenantId), new CachedText(path), AssetLifetime);

    public bool TryGetTenantById(Guid tenantId, out TenantInfo? tenant) =>
        _cache.TryGetValue(TenantByIdKey(tenantId), out tenant);

    public bool TryGetTenantBySlug(string slug, out TenantInfo? tenant) =>
        _cache.TryGetValue(TenantBySlugKey(slug), out tenant);

    public void SetTenant(TenantInfo tenant)
    {
        _cache.Set(TenantByIdKey(tenant.Id), tenant, AssetLifetime);
        _cache.Set(TenantBySlugKey(tenant.Slug), tenant, AssetLifetime);
    }

    /// <summary>Drops everything cached for a single user (roles, active state, image).</summary>
    public void InvalidateUser(Guid userId) =>
        _userGenerations.AddOrUpdate(userId, 1, static (_, current) => current + 1);

    /// <summary>Drops all cached snapshots and tenant metadata (tenant/role/access changes).</summary>
    public void InvalidateAll() => Interlocked.Increment(ref _globalGeneration);

    private long GlobalGeneration => Interlocked.Read(ref _globalGeneration);

    private long UserGeneration(Guid userId) =>
        _userGenerations.TryGetValue(userId, out var generation) ? generation : 0;

    private string SnapshotKey(Guid userId) =>
        $"perm:s:{GlobalGeneration}:{UserGeneration(userId)}:{userId:N}";

    private string ProfileImageKey(Guid userId) =>
        $"perm:p:{GlobalGeneration}:{UserGeneration(userId)}:{userId:N}";

    private string TenantLogoKey(Guid tenantId) =>
        $"perm:l:{GlobalGeneration}:{tenantId:N}";

    private string TenantByIdKey(Guid tenantId) =>
        $"perm:ti:{GlobalGeneration}:{tenantId:N}";

    private string TenantBySlugKey(string slug) =>
        $"perm:ts:{GlobalGeneration}:{slug}";

    private sealed record CachedText(string? Value);
}
