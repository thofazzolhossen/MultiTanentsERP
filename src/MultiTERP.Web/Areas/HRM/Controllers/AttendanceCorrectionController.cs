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
public sealed class AttendanceCorrectionController : BaseController
{
    private readonly IAttendanceCorrectionService _attendance;
    private readonly IPermissionService _permissions;
    private readonly IValidator<AttendanceCorrectionRequest> _validator;

    public AttendanceCorrectionController(
        IAttendanceCorrectionService attendance,
        IPermissionService permissions,
        IValidator<AttendanceCorrectionRequest> validator)
    {
        _attendance = attendance;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceCorrection, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceCorrection, CrudAction.Read)]
    public async Task<IActionResult> List(
        DateTime? fromDate,
        DateTime? toDate,
        Guid? employeeId,
        string? status,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken)
    {
        var rows = await _attendance.GetAllAsync(
            fromDate, toDate, employeeId, status,
            branchIds, departmentIds, sectionIds, employeeIds,
            cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceCorrection, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _attendance.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceCorrection, CrudAction.Update)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var row = await _attendance.GetAsync(id, cancellationToken);
        return row is null ? NotFound() : Json(row);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmAttendanceCorrection, CrudAction.Update)]
    public async Task<IActionResult> Correct(
        Guid id,
        AttendanceCorrectionRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _attendance.CorrectAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Attendance record corrected." });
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
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmAttendanceCorrection, CrudAction.Update);
    }
}
