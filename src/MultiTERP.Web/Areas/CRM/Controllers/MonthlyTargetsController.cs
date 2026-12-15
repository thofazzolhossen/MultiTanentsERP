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
public sealed class MonthlyTargetsController : BaseController
{
    private readonly IMonthlyTargetsService _targets;
    private readonly IPermissionService _permissions;
    private readonly IValidator<MonthlyTargetRequest> _validator;

    public MonthlyTargetsController(
        IMonthlyTargetsService targets,
        IPermissionService permissions,
        IValidator<MonthlyTargetRequest> validator)
    {
        _targets = targets;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmMonthlyTargets, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);

        var page = await _targets.GetPageAsync(cancellationToken);
        return View("MonthlyTargetsIndex", page);
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmMonthlyTargets, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var targets = await _targets.GetAllAsync(cancellationToken);
        return Json(targets);
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmMonthlyTargets, CrudAction.Read)]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
    {
        var summary = await _targets.GetSummaryAsync(cancellationToken);
        return Json(summary);
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmMonthlyTargets, CrudAction.Create)]
    public async Task<IActionResult> Create(
        MonthlyTargetRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        if (!await _targets.OwnerExistsAsync(request.AssignedUserId, cancellationToken))
        {
            ModelState.AddModelError(
                nameof(MonthlyTargetRequest.AssignedUserId),
                "Choose an owner from your workspace.");
            return ValidationError();
        }

        if (await _targets.TargetExistsAsync(
                request.Year,
                request.Month,
                request.AssignedUserId,
                excludeId: null,
                cancellationToken))
        {
            return DuplicateTarget();
        }

        var created = await _targets.CreateAsync(request, cancellationToken);

        return Json(new
        {
            success = true,
            message = $"{created.MonthLabel} target saved.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmMonthlyTargets, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        MonthlyTargetRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        if (!await _targets.OwnerExistsAsync(request.AssignedUserId, cancellationToken))
        {
            ModelState.AddModelError(
                nameof(MonthlyTargetRequest.AssignedUserId),
                "Choose an owner from your workspace.");
            return ValidationError();
        }

        if (await _targets.TargetExistsAsync(
                request.Year,
                request.Month,
                request.AssignedUserId,
                id,
                cancellationToken))
        {
            return DuplicateTarget();
        }

        await _targets.UpdateAsync(id, request, cancellationToken);
        return Json(new { success = true, message = "Monthly target updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmMonthlyTargets, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _targets.DeleteAsync(id, cancellationToken);
        return Json(new { success = true, message = "Monthly target deleted." });
    }

    private IActionResult DuplicateTarget()
    {
        ModelState.AddModelError(
            nameof(MonthlyTargetRequest.AssignedUserId),
            "This owner already has a target for that month. Edit the existing target instead.");

        return ValidationError();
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

        ViewBag.CanCreate = snapshot.Can(PageKeys.CrmMonthlyTargets, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.CrmMonthlyTargets, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.CrmMonthlyTargets, CrudAction.Delete);
        ViewBag.CanViewDeals = snapshot.Can(PageKeys.CrmDeals, CrudAction.Read);
    }
}
