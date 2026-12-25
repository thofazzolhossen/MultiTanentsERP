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
public sealed class LoanRecoveryController : PayrollControllerBase
{
    private readonly IEmployeeLoanRecoveryService _recoveries;
    private readonly IValidator<EmployeeLoanRecoveryRequest> _validator;

    public LoanRecoveryController(
        IEmployeeLoanRecoveryService recoveries,
        IPermissionService permissions,
        IValidator<EmployeeLoanRecoveryRequest> validator)
        : base(permissions)
    {
        _recoveries = recoveries;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLoanRecovery, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmLoanRecovery, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLoanRecovery, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? loanId,
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken) =>
        Json(await _recoveries.GetAllAsync(loanId, branchId, employeeId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLoanRecovery, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _recoveries.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmLoanRecovery, CrudAction.Create)]
    public async Task<IActionResult> Create(EmployeeLoanRecoveryRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _recoveries.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Loan recovery recorded.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLoanRecovery, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _recoveries.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Loan recovery deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
