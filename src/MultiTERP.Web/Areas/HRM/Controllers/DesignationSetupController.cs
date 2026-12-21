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
public sealed class DesignationSetupController : BaseController
{
    private readonly IDesignationService _designations;
    private readonly IPermissionService _permissions;
    private readonly IValidator<DesignationRequest> _validator;

    public DesignationSetupController(
        IDesignationService designations,
        IPermissionService permissions,
        IValidator<DesignationRequest> validator)
    {
        _designations = designations;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmDesignationSetup, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmDesignationSetup, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var designations = await _designations.GetAllAsync(cancellationToken);
        return Json(designations);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmDesignationSetup, CrudAction.Create)]
    public async Task<IActionResult> Create(
        DesignationRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        DesignationDto created;
        try
        {
            created = await _designations.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new
        {
            success = true,
            message = "Designation created.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmDesignationSetup, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        DesignationRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _designations.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Designation updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmDesignationSetup, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _designations.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Designation deleted." });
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

        return BadRequest(new
        {
            success = false,
            message = "Please fix the highlighted fields.",
            errors
        });
    }

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmDesignationSetup, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmDesignationSetup, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmDesignationSetup, CrudAction.Delete);
    }
}
