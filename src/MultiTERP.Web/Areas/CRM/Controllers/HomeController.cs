using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;

namespace MultiTERP.Web.Areas.CRM.Controllers;

/// <summary>Landing page for /CRM so the area root is never a 404.</summary>
[Area("CRM")]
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

        if (snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Read))
        {
            return RedirectToAction("Index", "CustomerTypes");
        }

        if (snapshot.Can(PageKeys.CrmLeadSources, CrudAction.Read))
        {
            return RedirectToAction("Index", "LeadSources");
        }

        if (snapshot.Can(PageKeys.CrmSalesPipelines, CrudAction.Read))
        {
            return RedirectToAction("Index", "SalesPipelines");
        }

        return RedirectToAction("Index", "Home", new { area = "" });
    }
}
