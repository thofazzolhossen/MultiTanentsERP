using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.CRM.Controllers;

/// <summary>
/// The CRM command centre: a single, live view of pipeline value,
/// follow-up pressure, revenue momentum and the leads that need attention.
/// </summary>
[Area("CRM")]
[Authorize]
[RequireModule(ModuleKeys.Crm)]
public sealed class DashboardController : BaseController
{
    private readonly ICrmDashboardService _dashboard;
    private readonly IPermissionService _permissions;

    public DashboardController(ICrmDashboardService dashboard, IPermissionService permissions)
    {
        _dashboard = dashboard;
        _permissions = permissions;
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmDashboard, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);

        ViewBag.CanViewLeads = snapshot.Can(PageKeys.CrmLeads, CrudAction.Read);
        ViewBag.CanViewLeadDetails = snapshot.Can(PageKeys.CrmLeadDetails, CrudAction.Read);
        ViewBag.CanViewFollowUps = snapshot.Can(PageKeys.CrmFollowUps, CrudAction.Read);
        ViewBag.CanViewDeals = snapshot.Can(PageKeys.CrmDeals, CrudAction.Read);
        ViewBag.CanViewSources = snapshot.Can(PageKeys.CrmLeadSources, CrudAction.Read);
        ViewBag.CanViewStages = snapshot.Can(PageKeys.CrmLeadStages, CrudAction.Read);

        var model = await _dashboard.GetAsync(cancellationToken);

        return View("DashboardIndex", model);
    }
}
