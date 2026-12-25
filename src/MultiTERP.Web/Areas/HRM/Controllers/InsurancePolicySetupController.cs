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
public sealed class InsurancePolicySetupController : PayrollControllerBase
{
    private readonly IInsurancePolicySetupService _setups;
    private readonly IValidator<InsurancePolicySetupRequest> _validator;

    public InsurancePolicySetupController(
        IInsurancePolicySetupService setups,
        IPermissionService permissions,
        IValidator<InsurancePolicySetupRequest> validator)
        : base(permissions)
    {
        _setups = setups;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmInsurancePolicySetup, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmInsurancePolicySetup, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmInsurancePolicySetup, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Json(await _setups.GetAllAsync(cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmInsurancePolicySetup, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _setups.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmInsurancePolicySetup, CrudAction.Create)]
    public async Task<IActionResult> Create(InsurancePolicySetupRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _setups.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Insurance policy created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmInsurancePolicySetup, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, InsurancePolicySetupRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _setups.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Insurance policy updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmInsurancePolicySetup, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _setups.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Insurance policy deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
