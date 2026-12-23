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
public sealed class WeeklyOffSetupController : BaseController
{
    private readonly IWeeklyOffSetupService _weeklyOffs;
    private readonly IPermissionService _permissions;
    private readonly IValidator<WeeklyOffSetupRequest> _validator;

    public WeeklyOffSetupController(
        IWeeklyOffSetupService weeklyOffs,
        IPermissionService permissions,
        IValidator<WeeklyOffSetupRequest> validator)
    {
        _weeklyOffs = weeklyOffs;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmWeeklyOffSetup, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmWeeklyOffSetup, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var rows = await _weeklyOffs.GetAllAsync(cancellationToken);
        return Json(rows);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmWeeklyOffSetup, CrudAction.Create)]
    public async Task<IActionResult> Create(WeeklyOffSetupRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        WeeklyOffSetupDto created;
        try
        {
            created = await _weeklyOffs.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Weekly off setup created.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmWeeklyOffSetup, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, WeeklyOffSetupRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _weeklyOffs.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Weekly off setup updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmWeeklyOffSetup, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _weeklyOffs.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Weekly off setup deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmWeeklyOffSetup, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmWeeklyOffSetup, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmWeeklyOffSetup, CrudAction.Delete);
    }
}
