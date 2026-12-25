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
public sealed class GratuityCalculationController : PayrollControllerBase
{
    private readonly IGratuityCalculationService _calculations;
    private readonly IValidator<GratuityCalculationRequest> _validator;

    public GratuityCalculationController(
        IGratuityCalculationService calculations,
        IPermissionService permissions,
        IValidator<GratuityCalculationRequest> validator)
        : base(permissions)
    {
        _calculations = calculations;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmGratuityCalculation, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmGratuityCalculation, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmGratuityCalculation, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _calculations.GetAllAsync(branchId, employeeId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmGratuityCalculation, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _calculations.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmGratuityCalculation, CrudAction.Create)]
    public async Task<IActionResult> Create(GratuityCalculationRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _calculations.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Gratuity calculated.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmGratuityCalculation, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, GratuityCalculationRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _calculations.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Gratuity calculation updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmGratuityCalculation, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _calculations.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Gratuity calculation deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmGratuityCalculation, CrudAction.Update)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var approved = await _calculations.ApproveAsync(id, cancellationToken);
            return Json(new { success = true, message = "Gratuity calculation approved.", data = approved });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
