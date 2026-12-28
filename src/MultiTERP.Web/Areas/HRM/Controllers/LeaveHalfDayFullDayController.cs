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
public sealed class LeaveHalfDayFullDayController : BaseController
{
    private readonly ILeaveDayTypeService _dayTypes;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeaveDayTypeRequest> _validator;
    private readonly IApplicationDbContext _db;

    public LeaveHalfDayFullDayController(
        ILeaveDayTypeService dayTypes,
        IPermissionService permissions,
        IValidator<LeaveDayTypeRequest> validator,
        IApplicationDbContext db)
    {
        _dayTypes = dayTypes;
        _permissions = permissions;
        _validator = validator;
        _db = db;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveHalfDayFullDay, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveHalfDayFullDay, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _dayTypes.GetAllAsync(branchIds, departmentIds, sectionIds, employeeIds, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveHalfDayFullDay, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await HrmOrganizationLookups.BuildAsync(_db, cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveHalfDayFullDay, CrudAction.Create)]
    public async Task<IActionResult> Create(LeaveDayTypeRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _dayTypes.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Leave day type created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveHalfDayFullDay, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, LeaveDayTypeRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _dayTypes.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Leave day type updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveHalfDayFullDay, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _dayTypes.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Leave day type deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmLeaveHalfDayFullDay, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmLeaveHalfDayFullDay, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmLeaveHalfDayFullDay, CrudAction.Delete);
    }
}
