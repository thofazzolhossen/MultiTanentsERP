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
public sealed class MedicalBenefitSetupController : PayrollControllerBase
{
    private readonly IMedicalBenefitSetupService _setups;
    private readonly IValidator<MedicalBenefitSetupRequest> _validator;

    public MedicalBenefitSetupController(
        IMedicalBenefitSetupService setups,
        IPermissionService permissions,
        IValidator<MedicalBenefitSetupRequest> validator)
        : base(permissions)
    {
        _setups = setups;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmMedicalBenefitSetup, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmMedicalBenefitSetup, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmMedicalBenefitSetup, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Json(await _setups.GetAllAsync(cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmMedicalBenefitSetup, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _setups.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmMedicalBenefitSetup, CrudAction.Create)]
    public async Task<IActionResult> Create(MedicalBenefitSetupRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _setups.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Medical benefit plan created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmMedicalBenefitSetup, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, MedicalBenefitSetupRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _setups.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Medical benefit plan updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmMedicalBenefitSetup, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _setups.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Medical benefit plan deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
