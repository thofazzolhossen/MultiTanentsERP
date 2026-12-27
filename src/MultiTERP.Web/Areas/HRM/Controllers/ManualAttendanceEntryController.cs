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
public sealed class ManualAttendanceEntryController : BaseController
{
    private readonly IManualAttendanceService _attendance;
    private readonly IPermissionService _permissions;
    private readonly IValidator<AttendanceRecordRequest> _validator;

    public ManualAttendanceEntryController(
        IManualAttendanceService attendance,
        IPermissionService permissions,
        IValidator<AttendanceRecordRequest> validator)
    {
        _attendance = attendance;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmManualAttendanceEntry, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmManualAttendanceEntry, CrudAction.Read)]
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
    [RequirePermission(PageKeys.HrmManualAttendanceEntry, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _attendance.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmManualAttendanceEntry, CrudAction.Read)]
    public async Task<IActionResult> ResolveShift(
        Guid employeeId,
        DateTime date,
        CancellationToken cancellationToken)
    {
        if (employeeId == Guid.Empty || date == default)
        {
            return Json(null);
        }

        try
        {
            var preview = await _attendance.ResolveShiftAsync(employeeId, date, cancellationToken);
            return Json(preview);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmManualAttendanceEntry, CrudAction.Create)]
    public async Task<IActionResult> Create(
        AttendanceRecordRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        AttendanceRecordDto created;
        try
        {
            created = await _attendance.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Attendance record created.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmManualAttendanceEntry, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        AttendanceRecordRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _attendance.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Attendance record updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmManualAttendanceEntry, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _attendance.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Attendance record deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmManualAttendanceEntry, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmManualAttendanceEntry, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmManualAttendanceEntry, CrudAction.Delete);
    }
}
