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
public sealed class LeaveBalanceAdjustmentController : BaseController
{
    private readonly ILeaveBalanceAdjustmentService _adjustments;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeaveBalanceAdjustmentRequest> _validator;

    public LeaveBalanceAdjustmentController(
        ILeaveBalanceAdjustmentService adjustments,
        IPermissionService permissions,
        IValidator<LeaveBalanceAdjustmentRequest> validator)
    {
        _adjustments = adjustments;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveBalanceAdjustment, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveBalanceAdjustment, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        string? adjustmentType,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _adjustments.GetAllAsync(
            leaveYear,
            employeeId,
            leaveTypeId,
            adjustmentType,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveBalanceAdjustment, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _adjustments.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveBalanceAdjustment, CrudAction.Create)]
    public async Task<IActionResult> Create(
        LeaveBalanceAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _adjustments.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Leave balance adjusted.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveBalanceAdjustment, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        LeaveBalanceAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _adjustments.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Leave balance adjustment updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveBalanceAdjustment, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _adjustments.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Leave balance adjustment deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmLeaveBalanceAdjustment, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmLeaveBalanceAdjustment, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmLeaveBalanceAdjustment, CrudAction.Delete);
    }
}
