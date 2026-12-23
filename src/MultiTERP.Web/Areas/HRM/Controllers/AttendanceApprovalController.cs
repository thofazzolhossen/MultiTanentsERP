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
public sealed class AttendanceApprovalController : BaseController
{
    private readonly IAttendanceApprovalService _approvals;
    private readonly IPermissionService _permissions;
    private readonly IValidator<AttendanceDecisionRequest> _validator;

    public AttendanceApprovalController(
        IAttendanceApprovalService approvals,
        IPermissionService permissions,
        IValidator<AttendanceDecisionRequest> validator)
    {
        _approvals = approvals;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceApproval, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceApproval, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        Guid? employeeId,
        CancellationToken cancellationToken)
    {
        var rows = await _approvals.GetAllAsync(status, employeeId, cancellationToken);
        return Json(rows);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmAttendanceApproval, CrudAction.Update)]
    public async Task<IActionResult> Approve(
        Guid id,
        AttendanceDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _approvals.ApproveAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Regularization request approved." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmAttendanceApproval, CrudAction.Update)]
    public async Task<IActionResult> Reject(
        Guid id,
        AttendanceDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _approvals.RejectAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Regularization request rejected." });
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
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmAttendanceApproval, CrudAction.Update);
    }
}
