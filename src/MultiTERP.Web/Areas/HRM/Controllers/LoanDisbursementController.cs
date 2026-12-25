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
public sealed class LoanDisbursementController : PayrollControllerBase
{
    private readonly IEmployeeLoanDisbursementService _disbursements;
    private readonly IValidator<EmployeeLoanDisbursementRequest> _validator;

    public LoanDisbursementController(
        IEmployeeLoanDisbursementService disbursements,
        IPermissionService permissions,
        IValidator<EmployeeLoanDisbursementRequest> validator)
        : base(permissions)
    {
        _disbursements = disbursements;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLoanDisbursement, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmLoanDisbursement, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLoanDisbursement, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        Guid? branchId,
        CancellationToken cancellationToken) =>
        Json(await _disbursements.GetAllAsync(status, branchId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLoanDisbursement, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _disbursements.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmLoanDisbursement, CrudAction.Update)]
    public async Task<IActionResult> Disburse(
        Guid id,
        EmployeeLoanDisbursementRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var disbursed = await _disbursements.DisburseAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Loan disbursed.", data = disbursed });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
