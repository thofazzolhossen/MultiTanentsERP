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
public sealed class GratuitySettlementController : PayrollControllerBase
{
    private readonly IGratuitySettlementService _settlements;
    private readonly IValidator<GratuitySettlementRequest> _validator;

    public GratuitySettlementController(
        IGratuitySettlementService settlements,
        IPermissionService permissions,
        IValidator<GratuitySettlementRequest> validator)
        : base(permissions)
    {
        _settlements = settlements;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmGratuitySettlement, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmGratuitySettlement, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmGratuitySettlement, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken) =>
        Json(await _settlements.GetAllAsync(status, branchId, employeeId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmGratuitySettlement, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _settlements.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmGratuitySettlement, CrudAction.Create)]
    public async Task<IActionResult> Create(GratuitySettlementRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _settlements.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Gratuity settlement created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmGratuitySettlement, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, GratuitySettlementRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _settlements.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Gratuity settlement updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmGratuitySettlement, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _settlements.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Gratuity settlement deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmGratuitySettlement, CrudAction.Update)]
    public async Task<IActionResult> Settle(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var settled = await _settlements.SettleAsync(id, cancellationToken);
            return Json(new { success = true, message = "Gratuity settlement completed.", data = settled });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
