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
public sealed class LeaveReasonController : BaseController
{
    private readonly ILeaveReasonService _reasons;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeaveReasonRequest> _validator;
    private readonly IApplicationDbContext _db;

    public LeaveReasonController(
        ILeaveReasonService reasons,
        IPermissionService permissions,
        IValidator<LeaveReasonRequest> validator,
        IApplicationDbContext db)
    {
        _reasons = reasons;
        _permissions = permissions;
        _validator = validator;
        _db = db;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveReason, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveReason, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _reasons.GetAllAsync(branchIds, departmentIds, sectionIds, employeeIds, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveReason, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await HrmOrganizationLookups.BuildAsync(_db, cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveReason, CrudAction.Create)]
    public async Task<IActionResult> Create(LeaveReasonRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _reasons.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Leave reason created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveReason, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, LeaveReasonRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _reasons.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Leave reason updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveReason, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _reasons.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Leave reason deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmLeaveReason, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmLeaveReason, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmLeaveReason, CrudAction.Delete);
    }
}
