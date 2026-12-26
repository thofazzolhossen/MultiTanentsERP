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
public sealed class EmployeeBiometricMappingController : BaseController
{
    private readonly IEmployeeBiometricMappingService _mappings;
    private readonly IPermissionService _permissions;
    private readonly IValidator<EmployeeBiometricMappingRequest> _validator;

    public EmployeeBiometricMappingController(
        IEmployeeBiometricMappingService mappings,
        IPermissionService permissions,
        IValidator<EmployeeBiometricMappingRequest> validator)
    {
        _mappings = mappings;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeBiometricMapping, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeBiometricMapping, CrudAction.Read)]
    public async Task<IActionResult> List(string? search, CancellationToken cancellationToken)
    {
        var rows = await _mappings.GetAllAsync(search, cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeBiometricMapping, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _mappings.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeBiometricMapping, CrudAction.Create)]
    public async Task<IActionResult> Create(
        EmployeeBiometricMappingRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        EmployeeBiometricMappingDto created;
        try
        {
            created = await _mappings.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Biometric mapping saved.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeBiometricMapping, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        EmployeeBiometricMappingRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _mappings.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
        catch (NotFoundException exception)
        {
            return ActionError(exception.Message);
        }

        return Json(new { success = true, message = "Biometric mapping updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeBiometricMapping, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _mappings.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
        catch (NotFoundException exception)
        {
            return ActionError(exception.Message);
        }

        return Json(new { success = true, message = "Biometric mapping deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmEmployeeBiometricMapping, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmEmployeeBiometricMapping, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmEmployeeBiometricMapping, CrudAction.Delete);
    }
}
