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
public sealed class UnmatchedPunchesController : BaseController
{
    private readonly IAttendancePunchQueueService _queue;
    private readonly IPermissionService _permissions;
    private readonly IValidator<AssignUnmatchedPunchRequest> _assignValidator;
    private readonly IValidator<DeviceLogProcessRequest> _processValidator;

    public UnmatchedPunchesController(
        IAttendancePunchQueueService queue,
        IPermissionService permissions,
        IValidator<AssignUnmatchedPunchRequest> assignValidator,
        IValidator<DeviceLogProcessRequest> processValidator)
    {
        _queue = queue;
        _permissions = permissions;
        _assignValidator = assignValidator;
        _processValidator = processValidator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmUnmatchedPunches, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmUnmatchedPunches, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? deviceId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var rows = await _queue.GetQueueAsync(deviceId, fromDate, toDate, cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmUnmatchedPunches, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _queue.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmUnmatchedPunches, CrudAction.Update)]
    public async Task<IActionResult> Assign(
        Guid id,
        AssignUnmatchedPunchRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_assignValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var result = await _queue.AssignAndReprocessAsync(id, request, cancellationToken);
            return Json(new { success = true, message = result.Message, data = result });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
        catch (NotFoundException exception)
        {
            return ActionError(exception.Message);
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmUnmatchedPunches, CrudAction.Update)]
    public async Task<IActionResult> Reprocess(
        DeviceLogProcessRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_processValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var result = await _queue.ReprocessAsync(request, cancellationToken);
            return Json(new { success = true, message = result.Message, data = result });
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
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmUnmatchedPunches, CrudAction.Update);
    }
}
