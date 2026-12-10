using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.CRM.Controllers;

[Area("CRM")]
[Authorize]
[RequireModule(ModuleKeys.Crm)]
public sealed class DealsController : BaseController
{
    private readonly ICrmLeadsService _leads;
    private readonly IPermissionService _permissions;

    public DealsController(ICrmLeadsService leads, IPermissionService permissions)
    {
        _leads = leads;
        _permissions = permissions;
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmDeals, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanViewLead = snapshot.Can(PageKeys.CrmLeadDetails, CrudAction.Read);
        ViewBag.CanRevert = snapshot.Can(PageKeys.CrmLeads, CrudAction.Update);

        return View("DealsIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmDeals, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var deals = await _leads.GetDealsAsync(cancellationToken);
        return Json(deals);
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Update)]
    public async Task<IActionResult> Revert(Guid id, CancellationToken cancellationToken)
    {
        await _leads.RevertDealAsync(id, cancellationToken);

        return Json(new
        {
            success = true,
            message = "Deal removed. The lead can be moved to deals again.",
            leadUrl = Url.Action("Index", "Leads", new { area = "CRM" })
        });
    }
}
