using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;

namespace MultiTERP.Web.Areas.Automation.Controllers;

/// <summary>Landing page for /Automation so the area root is never a 404.</summary>
[Area("Automation")]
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
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);

        if (snapshot.Can(PageKeys.AutomationGoogleSheet, CrudAction.Read))
        {
            return RedirectToAction("Index", "GoogleSheet");
        }

        if (snapshot.Can(PageKeys.AutomationFacebookMessenger, CrudAction.Read))
        {
            return RedirectToAction("Index", "FacebookMessenger");
        }

        return RedirectToAction("Index", "Home", new { area = "" });
    }
}
