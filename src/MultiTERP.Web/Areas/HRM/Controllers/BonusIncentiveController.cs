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
public sealed class BonusIncentiveController : PayrollControllerBase
{
    private readonly IBonusIncentiveService _entries;
    private readonly IValidator<BonusIncentiveEntryRequest> _validator;

    public BonusIncentiveController(
        IBonusIncentiveService entries,
        IPermissionService permissions,
        IValidator<BonusIncentiveEntryRequest> validator)
        : base(permissions)
    {
        _entries = entries;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmBonusIncentive, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmBonusIncentive, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmBonusIncentive, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _entries.GetAllAsync(payYear, payMonth, branchId, employeeId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmBonusIncentive, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _entries.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmBonusIncentive, CrudAction.Create)]
    public async Task<IActionResult> Create(BonusIncentiveEntryRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _entries.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Bonus / incentive entry created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmBonusIncentive, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        BonusIncentiveEntryRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _entries.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Bonus / incentive entry updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmBonusIncentive, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _entries.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Bonus / incentive entry deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
