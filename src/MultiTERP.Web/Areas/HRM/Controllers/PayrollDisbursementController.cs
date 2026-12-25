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
public sealed class PayrollDisbursementController : PayrollControllerBase
{
    private readonly IPayrollDisbursementService _disbursement;
    private readonly IValidator<PayrollDisbursementRequest> _validator;

    public PayrollDisbursementController(
        IPayrollDisbursementService disbursement,
        IPermissionService permissions,
        IValidator<PayrollDisbursementRequest> validator)
        : base(permissions)
    {
        _disbursement = disbursement;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollDisbursement, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmPayrollDisbursement, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollDisbursement, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken) =>
        Json(await _disbursement.GetRunsAsync(status, payYear, payMonth, branchId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollDisbursement, CrudAction.Read)]
    public async Task<IActionResult> Lines(Guid? runId, CancellationToken cancellationToken) =>
        Json(await _disbursement.GetLinesAsync(runId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollDisbursement, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _disbursement.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollDisbursement, CrudAction.Update)]
    public async Task<IActionResult> Disburse(
        Guid id,
        PayrollDisbursementRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var disbursed = await _disbursement.DisburseAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Payroll run marked as disbursed.", data = disbursed });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
