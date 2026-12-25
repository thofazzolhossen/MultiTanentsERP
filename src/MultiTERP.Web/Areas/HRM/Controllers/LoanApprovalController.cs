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
public sealed class LoanApprovalController : PayrollControllerBase
{
    private readonly IEmployeeLoanApprovalService _approvals;
    private readonly IValidator<LoanDecisionRequest> _validator;

    public LoanApprovalController(
        IEmployeeLoanApprovalService approvals,
        IPermissionService permissions,
        IValidator<LoanDecisionRequest> validator)
        : base(permissions)
    {
        _approvals = approvals;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLoanApproval, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmLoanApproval, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLoanApproval, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        Guid? branchId,
        CancellationToken cancellationToken) =>
        Json(await _approvals.GetAllAsync(status, branchId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLoanApproval, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _approvals.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmLoanApproval, CrudAction.Update)]
    public async Task<IActionResult> Approve(Guid id, LoanDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var approved = await _approvals.ApproveAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Loan application approved.", data = approved });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLoanApproval, CrudAction.Update)]
    public async Task<IActionResult> Reject(Guid id, LoanDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var rejected = await _approvals.RejectAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Loan application rejected.", data = rejected });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
