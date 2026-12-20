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

        if (snapshot.Can(PageKeys.CrmDashboard, CrudAction.Read))
        {
            return RedirectToAction("Index", "Dashboard");
        }

        if (snapshot.Can(PageKeys.CrmSalesExecutiveDashboard, CrudAction.Read))
        {
            return RedirectToAction("SalesExecutive", "Dashboard");
        }

        if (snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Read))
        {
            return RedirectToAction("Index", "CustomerTypes");
        }

        if (snapshot.Can(PageKeys.CrmLeadSources, CrudAction.Read))
        {
            return RedirectToAction("Index", "LeadSources");
        }

        if (snapshot.Can(PageKeys.CrmLeadStages, CrudAction.Read))
        {
            return RedirectToAction("Index", "LeadStages");
        }

        if (snapshot.Can(PageKeys.CrmSalesPipelines, CrudAction.Read))
        {
            return RedirectToAction("Index", "SalesPipelines");
        }

        if (snapshot.Can(PageKeys.CrmServices, CrudAction.Read))
        {
            return RedirectToAction("Index", "Services");
        }

        if (snapshot.Can(PageKeys.CrmLeads, CrudAction.Read))
        {
            return RedirectToAction("Index", "Leads");
        }

        if (snapshot.Can(PageKeys.CrmDeals, CrudAction.Read))
        {
            return RedirectToAction("Index", "Deals");
        }

        if (snapshot.Can(PageKeys.CrmFollowUps, CrudAction.Read))
        {
            return RedirectToAction("Index", "FollowUps");
        }

        if (snapshot.Can(PageKeys.CrmLeadDetails, CrudAction.Read))
        {
            return RedirectToAction("Index", "LeadDetails");
        }

        if (snapshot.Can(PageKeys.CrmLeadStageHistories, CrudAction.Read))
        {
            return RedirectToAction("Index", "LeadStageHistories");
        }

        return RedirectToAction("Index", "Home", new { area = "" });
    }
}
