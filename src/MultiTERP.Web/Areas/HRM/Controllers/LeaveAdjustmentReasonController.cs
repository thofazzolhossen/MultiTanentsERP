using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class LeaveAdjustmentReasonController : BaseController
{
    private readonly ILeaveAdjustmentReasonService _reasons;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeaveAdjustmentReasonRequest> _validator;
    private readonly IApplicationDbContext _db;

    public LeaveAdjustmentReasonController(
        ILeaveAdjustmentReasonService reasons,
        IPermissionService permissions,
        IValidator<LeaveAdjustmentReasonRequest> validator,
        IApplicationDbContext db)
    {
        _reasons = reasons;
        _permissions = permissions;
        _validator = validator;
        _db = db;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveAdjustmentReason, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveAdjustmentReason, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _reasons.GetAllAsync(branchIds, departmentIds, sectionIds, employeeIds, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveAdjustmentReason, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await HrmOrganizationLookups.BuildAsync(_db, cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveAdjustmentReason, CrudAction.Create)]
    public async Task<IActionResult> Create(
        LeaveAdjustmentReasonRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _reasons.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Adjustment reason created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveAdjustmentReason, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        LeaveAdjustmentReasonRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _reasons.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Adjustment reason updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveAdjustmentReason, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _reasons.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Adjustment reason deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    private IActionResult ActionError(string message) =>
        BadRequest(new
        {
            success = false,
            message,
            errors = new Dictionary<string, string[]> { ["Form"] = [message] }
        });

    private IActionResult ValidationError()
    {
        var errors = ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray());
        return BadRequest(new { success = false, message = "Please fix the highlighted fields.", errors });
    }

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmLeaveAdjustmentReason, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmLeaveAdjustmentReason, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmLeaveAdjustmentReason, CrudAction.Delete);
    }
}
