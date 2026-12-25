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
public sealed class LoanApplicationController : PayrollControllerBase
{
    private readonly IEmployeeLoanApplicationService _applications;
    private readonly IValidator<EmployeeLoanApplicationRequest> _validator;

    public LoanApplicationController(
        IEmployeeLoanApplicationService applications,
        IPermissionService permissions,
        IValidator<EmployeeLoanApplicationRequest> validator)
        : base(permissions)
    {
        _applications = applications;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLoanApplication, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmLoanApplication, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLoanApplication, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        Guid? branchId,
        string? loanType,
        CancellationToken cancellationToken) =>
        Json(await _applications.GetAllAsync(status, branchId, loanType, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLoanApplication, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _applications.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmLoanApplication, CrudAction.Create)]
    public async Task<IActionResult> Create(EmployeeLoanApplicationRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _applications.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Loan application created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLoanApplication, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, EmployeeLoanApplicationRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _applications.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Loan application updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLoanApplication, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _applications.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Loan application deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
