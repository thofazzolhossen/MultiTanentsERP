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
public sealed class PayrollInputController : PayrollControllerBase
{
    private readonly IPayrollInputService _inputs;
    private readonly IValidator<PayrollInputRequest> _validator;
    private readonly IValidator<PayrollInputImportRequest> _importValidator;

    public PayrollInputController(
        IPayrollInputService inputs,
        IPermissionService permissions,
        IValidator<PayrollInputRequest> validator,
        IValidator<PayrollInputImportRequest> importValidator)
        : base(permissions)
    {
        _inputs = inputs;
        _validator = validator;
        _importValidator = importValidator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollInput, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmPayrollInput, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollInput, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken) =>
        Json(await _inputs.GetAllAsync(payYear, payMonth, branchId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollInput, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _inputs.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollInput, CrudAction.Create)]
    public async Task<IActionResult> Create(PayrollInputRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _inputs.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Payroll input created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollInput, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, PayrollInputRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _inputs.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Payroll input updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollInput, CrudAction.Update)]
    public async Task<IActionResult> Import(PayrollInputImportRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_importValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var result = await _inputs.ImportFromAttendanceAsync(request, cancellationToken);
            return Json(new
            {
                success = true,
                message = result.Message,
                data = result
            });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollInput, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _inputs.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Payroll input deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
