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
public sealed class OvertimeRequestController : BaseController
{
    private readonly IOvertimeRequestService _requests;
    private readonly IPermissionService _permissions;
    private readonly IValidator<OvertimeRequestRequest> _validator;

    public OvertimeRequestController(
        IOvertimeRequestService requests,
        IPermissionService permissions,
        IValidator<OvertimeRequestRequest> validator)
    {
        _requests = requests;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeRequest, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeRequest, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var rows = await _requests.GetAllAsync(status, employeeId, fromDate, toDate, cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeRequest, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _requests.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmOvertimeRequest, CrudAction.Create)]
    public async Task<IActionResult> Create(
        OvertimeRequestRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        OvertimeRequestDto created;
        try
        {
            created = await _requests.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Overtime request created.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmOvertimeRequest, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        OvertimeRequestRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _requests.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Overtime request updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmOvertimeRequest, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _requests.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Overtime request deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmOvertimeRequest, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmOvertimeRequest, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmOvertimeRequest, CrudAction.Delete);
    }
}
