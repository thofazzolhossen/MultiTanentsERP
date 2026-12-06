using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;

namespace MultiTERP.Web.Areas.Administration.Controllers;

/// <summary>Landing page for /Administration so the area root is never a 404.</summary>
[Area("Administration")]
[Authorize]
public sealed class HomeController : BaseController
{
    private readonly IPermissionService _permissions;

    public HomeController(IPermissionService permissions)
    {
        _permissions = permissions;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (IsHostUser)
        {
            return RedirectToAction("Index", "Tenants");
        }

        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        if (snapshot.Can(PageKeys.AdminUsers, CrudAction.Read))
        {
            return RedirectToAction("Index", "Users");
        }

        return RedirectToAction("Index", "Home", new { area = "" });
    }
}
