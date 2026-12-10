using FluentValidation;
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
public sealed class LeadStageHistoriesController : BaseController
{
    private readonly ILeadStageHistoriesService _histories;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeadStageHistoriesRequest> _validator;

    public LeadStageHistoriesController(
        ILeadStageHistoriesService histories,
        IPermissionService permissions,
        IValidator<LeadStageHistoriesRequest> validator)
    {
        _histories = histories;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeadStageHistories, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("LeadStageHistoriesIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeadStageHistories, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var rows = await _histories.GetAllAsync(cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeadStageHistories, CrudAction.Read)]
    public async Task<IActionResult> Options(CancellationToken cancellationToken)
    {
        var options = await _histories.GetOptionsAsync(cancellationToken);
        return Json(options);
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeadStageHistories, CrudAction.Create)]
    public async Task<IActionResult> Create(
        LeadStageHistoriesRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var created = await _histories.CreateAsync(request, cancellationToken);
        return Json(new
        {
            success = true,
            message = "Stage history entry created.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeadStageHistories, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _histories.DeleteAsync(id, cancellationToken);
        return Json(new { success = true, message = "Stage history entry deleted." });
    }

    private IActionResult ValidationError()
    {
        var errors = ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray());

        return BadRequest(new
        {
            success = false,
            message = "Please fix the highlighted fields.",
            errors
        });
    }

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.CrmLeadStageHistories, CrudAction.Create);
        ViewBag.CanUpdate = false;
        ViewBag.CanDelete = snapshot.Can(PageKeys.CrmLeadStageHistories, CrudAction.Delete);
    }
}
