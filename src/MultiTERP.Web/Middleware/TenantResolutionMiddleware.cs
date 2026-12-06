using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Constants;

namespace MultiTERP.Web.Middleware;

/// <summary>
/// Resolves the ambient tenant for the request and writes it to ITenantContext.
/// Authenticated users carry the tenant in their cookie. Host users get host context
/// (filters bypassed). Anonymous requests may pass X-Tenant for future API scenarios.
/// </summary>
public sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ITenantContextSetter tenantContext,
        ITenantStore tenantStore)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var isHost = string.Equals(
                context.User.FindFirst(AppClaimTypes.IsHost)?.Value,
                "true",
                StringComparison.OrdinalIgnoreCase);

            if (isHost)
            {
                tenantContext.SetHost();
            }
            else if (Guid.TryParse(context.User.FindFirst(AppClaimTypes.TenantId)?.Value, out var tenantId))
            {
                var tenant = await tenantStore.GetByIdAsync(tenantId, context.RequestAborted);
                if (tenant is null || !tenant.IsActive)
                {
                    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    context.Response.Redirect("/Account/Login?reason=tenant-inactive");
                    return;
                }

                tenantContext.SetTenant(tenant.Id, tenant.Slug);
            }
            else
            {
                tenantContext.Clear();
            }
        }
        else
        {
            var slug = context.Request.Headers[AppHeaders.Tenant].ToString();
            if (!string.IsNullOrWhiteSpace(slug))
            {
                var tenant = await tenantStore.GetBySlugAsync(slug, context.RequestAborted);
                if (tenant is { IsActive: true })
                {
                    tenantContext.SetTenant(tenant.Id, tenant.Slug);
                }
            }
        }

        await _next(context);
    }
}
