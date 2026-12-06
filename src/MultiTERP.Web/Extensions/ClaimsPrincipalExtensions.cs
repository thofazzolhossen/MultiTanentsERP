using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Shared.Constants;

namespace MultiTERP.Web.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    public static Guid? GetTenantId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirst(AppClaimTypes.TenantId)?.Value, out var id) ? id : null;

    public static bool IsHost(this ClaimsPrincipal principal) =>
        string.Equals(
            principal.FindFirst(AppClaimTypes.IsHost)?.Value,
            "true",
            StringComparison.OrdinalIgnoreCase);
}
