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
public sealed class OvertimeAdjustmentController : BaseController
{
    private readonly IOvertimeAdjustmentService _adjustments;
    private readonly IPermissionService _permissions;
    private readonly IValidator<OvertimeAdjustmentRequest> _validator;

    public OvertimeAdjustmentController(
        IOvertimeAdjustmentService adjustments,
        IPermissionService permissions,
        IValidator<OvertimeAdjustmentRequest> validator)
    {
        _adjustments = adjustments;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeAdjustment, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeAdjustment, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var rows = await _adjustments.GetAllAsync(employeeId, fromDate, toDate, cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeAdjustment, CrudAction.Read)]
    public async Task<IActionResult> Entries(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var rows = await _adjustments.GetEntriesAsync(employeeId, fromDate, toDate, cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeAdjustment, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _adjustments.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmOvertimeAdjustment, CrudAction.Create)]
    public async Task<IActionResult> Create(
        OvertimeAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        OvertimeAdjustmentDto created;
        try
        {
            created = await _adjustments.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Overtime adjustment applied.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmOvertimeAdjustment, CrudAction.Delete)]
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

        return Json(new { success = true, message = "Overtime adjustment reversed." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmOvertimeAdjustment, CrudAction.Create);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmOvertimeAdjustment, CrudAction.Delete);
    }
}
