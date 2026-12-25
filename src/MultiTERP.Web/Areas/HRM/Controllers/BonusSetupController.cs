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
public sealed class BonusSetupController : PayrollControllerBase
{
    private readonly IBonusSetupService _setups;
    private readonly IValidator<BonusSetupRequest> _validator;

    public BonusSetupController(
        IBonusSetupService setups,
        IPermissionService permissions,
        IValidator<BonusSetupRequest> validator)
        : base(permissions)
    {
        _setups = setups;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmBonusSetup, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmBonusSetup, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmBonusSetup, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Json(await _setups.GetAllAsync(cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmBonusSetup, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _setups.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmBonusSetup, CrudAction.Create)]
    public async Task<IActionResult> Create(BonusSetupRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _setups.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Bonus setup created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmBonusSetup, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, BonusSetupRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _setups.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Bonus setup updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmBonusSetup, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _setups.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Bonus setup deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
