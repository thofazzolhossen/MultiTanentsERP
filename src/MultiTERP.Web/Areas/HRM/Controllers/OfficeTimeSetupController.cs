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
public sealed class OfficeTimeSetupController : BaseController
{
    private readonly IOfficeTimeSetupService _setups;
    private readonly IPermissionService _permissions;
    private readonly IValidator<OfficeTimeSetupRequest> _validator;

    public OfficeTimeSetupController(
        IOfficeTimeSetupService setups,
        IPermissionService permissions,
        IValidator<OfficeTimeSetupRequest> validator)
    {
        _setups = setups;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOfficeTimeSetup, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOfficeTimeSetup, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var rows = await _setups.GetAllAsync(cancellationToken);
        return Json(rows);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmOfficeTimeSetup, CrudAction.Create)]
    public async Task<IActionResult> Create(OfficeTimeSetupRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        OfficeTimeSetupDto created;
        try
        {
            created = await _setups.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Office time setup created.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmOfficeTimeSetup, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, OfficeTimeSetupRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _setups.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Office time setup updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmOfficeTimeSetup, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _setups.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Office time setup deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmOfficeTimeSetup, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmOfficeTimeSetup, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmOfficeTimeSetup, CrudAction.Delete);
    }
}
