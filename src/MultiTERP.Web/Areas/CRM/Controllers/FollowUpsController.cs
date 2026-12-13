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
public sealed class FollowUpsController : BaseController
{
    private readonly ICrmFollowUpsService _followUps;
    private readonly IPermissionService _permissions;

    public FollowUpsController(
        ICrmFollowUpsService followUps,
        IPermissionService permissions)
    {
        _followUps = followUps;
        _permissions = permissions;
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmFollowUps, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.CrmFollowUps, CrudAction.Update);
        ViewBag.CanViewDetails = snapshot.Can(PageKeys.CrmLeadDetails, CrudAction.Read);
        ViewBag.CanViewLeads = snapshot.Can(PageKeys.CrmLeads, CrudAction.Read);

        return View("FollowUpsIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmFollowUps, CrudAction.Read)]
    public async Task<IActionResult> Board(CancellationToken cancellationToken)
    {
        var board = await _followUps.GetBoardAsync(cancellationToken);
        return Json(board);
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmFollowUps, CrudAction.Update)]
    public async Task<IActionResult> Reschedule(
        Guid id,
        CrmFollowUpUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _followUps.RescheduleAsync(id, request, cancellationToken);

        return Json(new
        {
            success = true,
            message = request.NextFollowUpDate is null
                ? "Follow-up cleared."
                : "Follow-up scheduled."
        });
    }
}
