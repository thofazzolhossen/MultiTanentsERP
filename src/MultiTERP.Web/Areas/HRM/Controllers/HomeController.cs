using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;

namespace MultiTERP.Web.Areas.HRM.Controllers;

/// <summary>Landing page for /HRM so the area root is never a 404.</summary>
[Area("HRM")]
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

        if (snapshot.Can(PageKeys.HrmEmployees, CrudAction.Read))
        {
            return RedirectToAction("Index", "Employees");
        }

        if (snapshot.Can(PageKeys.HrmDepartments, CrudAction.Read))
        {
            return RedirectToAction("Index", "Departments");
        }

        return RedirectToAction("Index", "Home", new { area = "" });
    }
}
