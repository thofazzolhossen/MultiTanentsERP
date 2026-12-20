using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Models;
using MultiTERP.Application.CRM;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.CRM.Controllers;

/// <summary>
/// Two CRM views built from the same live data service:
/// tenant admins get the company-wide command centre and sales executives
/// get a personal view limited to the leads assigned to them.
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
        var model = await _dashboard.GetAsync(cancellationToken);

        SetAccessFlags(snapshot);
        ViewBag.IsSalesExecutive = false;

        return View("DashboardIndex", model);
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmSalesExecutiveDashboard, CrudAction.Read)]
    public async Task<IActionResult> SalesExecutive(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        var model = await _dashboard.GetSalesExecutiveAsync(CurrentUserId, cancellationToken);

        SetAccessFlags(snapshot);
        ViewBag.IsSalesExecutive = true;

        return View("SalesExecutiveDashboard", model);
    }

    private void SetAccessFlags(UserAccessSnapshot snapshot)
    {
        ViewBag.CanViewLeads = snapshot.Can(PageKeys.CrmLeads, CrudAction.Read);
        ViewBag.CanViewLeadDetails = snapshot.Can(PageKeys.CrmLeadDetails, CrudAction.Read);
        ViewBag.CanViewFollowUps = snapshot.Can(PageKeys.CrmFollowUps, CrudAction.Read);
        ViewBag.CanViewDeals = snapshot.Can(PageKeys.CrmDeals, CrudAction.Read);
        ViewBag.CanViewSources = snapshot.Can(PageKeys.CrmLeadSources, CrudAction.Read);
        ViewBag.CanViewStages = snapshot.Can(PageKeys.CrmLeadStages, CrudAction.Read);
        ViewBag.CanViewMonthlyTargets = snapshot.Can(PageKeys.CrmMonthlyTargets, CrudAction.Read);
        ViewBag.CanViewAdminDashboard = snapshot.Can(PageKeys.CrmDashboard, CrudAction.Read);
        ViewBag.CanViewSalesExecutiveDashboard = snapshot.Can(PageKeys.CrmSalesExecutiveDashboard, CrudAction.Read);
    }
}
