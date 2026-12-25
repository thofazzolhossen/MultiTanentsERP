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
public sealed class PayrollDeductionController : PayrollControllerBase
{
    private readonly IPayrollDeductionService _deductions;
    private readonly IValidator<PayrollDeductionAdjustmentRequest> _validator;

    public PayrollDeductionController(
        IPayrollDeductionService deductions,
        IPermissionService permissions,
        IValidator<PayrollDeductionAdjustmentRequest> validator)
        : base(permissions)
    {
        _deductions = deductions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollDeduction, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmPayrollDeduction, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollDeduction, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _deductions.GetAllAsync(payYear, payMonth, branchId, employeeId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollDeduction, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _deductions.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollDeduction, CrudAction.Create)]
    public async Task<IActionResult> Create(
        PayrollDeductionAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _deductions.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Deduction / adjustment created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollDeduction, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        PayrollDeductionAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _deductions.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Deduction / adjustment updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollDeduction, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _deductions.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Deduction / adjustment deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
