using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class GratuityPolicySetupController : PayrollControllerBase
{
    private readonly IGratuityPolicySetupService _policies;
    private readonly IValidator<GratuityPolicySetupRequest> _validator;

    public GratuityPolicySetupController(
        IGratuityPolicySetupService policies,
        IPermissionService permissions,
        IValidator<GratuityPolicySetupRequest> validator)
        : base(permissions)
    {
        _policies = policies;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmGratuityPolicySetup, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmGratuityPolicySetup, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmGratuityPolicySetup, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Json(await _policies.GetAllAsync(cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmGratuityPolicySetup, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _policies.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmGratuityPolicySetup, CrudAction.Create)]
    public async Task<IActionResult> Create(GratuityPolicySetupRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _policies.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Gratuity policy created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmGratuityPolicySetup, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, GratuityPolicySetupRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _policies.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Gratuity policy updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmGratuityPolicySetup, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _policies.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Gratuity policy deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
