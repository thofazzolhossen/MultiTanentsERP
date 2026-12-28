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
public sealed class LeaveAdjustmentController : BaseController
{
    private readonly ILeaveAdjustmentService _adjustments;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeaveAdjustmentRequest> _validator;

    public LeaveAdjustmentController(
        ILeaveAdjustmentService adjustments,
        IPermissionService permissions,
        IValidator<LeaveAdjustmentRequest> validator)
    {
        _adjustments = adjustments;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveAdjustment, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveAdjustment, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken)
    {
        var rows = await _adjustments.GetAllAsync(
            leaveYear,
            employeeId,
            leaveTypeId,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveAdjustment, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _adjustments.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveAdjustment, CrudAction.Create)]
    public async Task<IActionResult> Create(
        LeaveAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        LeaveAdjustmentDto created;
        try
        {
            created = await _adjustments.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave balance adjusted.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveAdjustment, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _adjustments.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave adjustment reversed." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmLeaveAdjustment, CrudAction.Create);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmLeaveAdjustment, CrudAction.Delete);
    }
}
