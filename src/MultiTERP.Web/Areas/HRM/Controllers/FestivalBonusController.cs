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
public sealed class FestivalBonusController : PayrollControllerBase
{
    private readonly IFestivalBonusService _bonuses;
    private readonly IValidator<FestivalBonusEntryRequest> _validator;

    public FestivalBonusController(
        IFestivalBonusService bonuses,
        IPermissionService permissions,
        IValidator<FestivalBonusEntryRequest> validator)
        : base(permissions)
    {
        _bonuses = bonuses;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmFestivalBonus, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmFestivalBonus, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmFestivalBonus, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? bonusYear,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _bonuses.GetAllAsync(bonusYear, branchId, employeeId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmFestivalBonus, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _bonuses.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmFestivalBonus, CrudAction.Create)]
    public async Task<IActionResult> Create(FestivalBonusEntryRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _bonuses.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Festival bonus entry created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmFestivalBonus, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, FestivalBonusEntryRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _bonuses.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Festival bonus entry updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmFestivalBonus, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _bonuses.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Festival bonus entry deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmFestivalBonus, CrudAction.Update)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var approved = await _bonuses.ApproveAsync(id, cancellationToken);
            return Json(new { success = true, message = "Festival bonus approved.", data = approved });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmFestivalBonus, CrudAction.Update)]
    public async Task<IActionResult> MarkPaid(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var paid = await _bonuses.MarkPaidAsync(id, cancellationToken);
            return Json(new { success = true, message = "Festival bonus marked as paid.", data = paid });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
