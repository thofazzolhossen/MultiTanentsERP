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
public sealed class AttendanceDeviceLogsController : BaseController
{
    private readonly IAttendanceDeviceLogService _logs;
    private readonly IPermissionService _permissions;
    private readonly IValidator<AttendanceDeviceLogRequest> _createValidator;
    private readonly IValidator<DeviceLogProcessRequest> _processValidator;

    public AttendanceDeviceLogsController(
        IAttendanceDeviceLogService logs,
        IPermissionService permissions,
        IValidator<AttendanceDeviceLogRequest> createValidator,
        IValidator<DeviceLogProcessRequest> processValidator)
    {
        _logs = logs;
        _permissions = permissions;
        _createValidator = createValidator;
        _processValidator = processValidator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceDeviceLogs, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceDeviceLogs, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? deviceId,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var rows = await _logs.GetAllAsync(
            deviceId, status, fromDate, toDate, cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceDeviceLogs, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _logs.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmAttendanceDeviceLogs, CrudAction.Create)]
    public async Task<IActionResult> Create(
        AttendanceDeviceLogRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_createValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        AttendanceDeviceLogDto created;
        try
        {
            created = await _logs.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Device log captured.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmAttendanceDeviceLogs, CrudAction.Update)]
    public async Task<IActionResult> Process(
        DeviceLogProcessRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_processValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var result = await _logs.ProcessAsync(request, cancellationToken);
            return Json(new { success = true, message = result.Message, data = result });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmAttendanceDeviceLogs, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _logs.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Device log deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmAttendanceDeviceLogs, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmAttendanceDeviceLogs, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmAttendanceDeviceLogs, CrudAction.Delete);
    }
}
