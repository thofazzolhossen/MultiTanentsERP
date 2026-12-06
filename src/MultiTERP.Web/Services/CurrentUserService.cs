using System.Security.Claims;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Constants;

namespace MultiTERP.Web.Services;

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public Guid? UserId =>
        Guid.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public string? UserName => User?.FindFirstValue(ClaimTypes.Name);

    public string? DisplayName => User?.FindFirstValue(AppClaimTypes.DisplayName);

    public Guid? TenantId =>
        Guid.TryParse(User?.FindFirstValue(AppClaimTypes.TenantId), out var id) ? id : null;

    public string? TenantSlug => User?.FindFirstValue(AppClaimTypes.TenantSlug);

    public bool IsHost =>
        string.Equals(User?.FindFirstValue(AppClaimTypes.IsHost), "true", StringComparison.OrdinalIgnoreCase);
}

internal static class ClaimsPrincipalExtensions
{
    public static string? FindFirstValue(this ClaimsPrincipal principal, string claimType) =>
        principal.FindFirst(claimType)?.Value;
}
