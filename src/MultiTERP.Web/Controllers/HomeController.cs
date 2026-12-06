using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Web.Models;

namespace MultiTERP.Web.Controllers;

[Authorize]
public sealed class HomeController : BaseController
{
    private readonly IPermissionService _permissions;
    private readonly ITenantStore _tenantStore;
    private readonly ILogger<HomeController> _logger;

    public HomeController(
        IPermissionService permissions,
        ITenantStore tenantStore,
        ILogger<HomeController> logger)
    {
        _permissions = permissions;
        _tenantStore = tenantStore;
        _logger = logger;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);

        var model = new DashboardViewModel
        {
            Access = snapshot
        };

        if (snapshot.IsHost)
        {
            var tenants = await _tenantStore.GetAllAsync(cancellationToken);
            model.TenantCount = tenants.Count;
            model.ActiveTenantCount = tenants.Count(t => t.IsActive);
        }
        else if (snapshot.TenantId is Guid tenantId)
        {
            var tenant = await _tenantStore.GetByIdAsync(tenantId, cancellationToken);
            model.TenantName = tenant?.Name;
        }

        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Error()
    {
        _logger.LogWarning("Unhandled request error rendered the error page.");
        return View();
    }
}
