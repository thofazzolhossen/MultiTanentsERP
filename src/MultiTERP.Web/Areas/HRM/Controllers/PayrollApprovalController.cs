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
public sealed class PayrollApprovalController : PayrollControllerBase
{
    private readonly IPayrollApprovalService _approval;
    private readonly IValidator<PayrollDecisionRequest> _validator;

    public PayrollApprovalController(
        IPayrollApprovalService approval,
        IPermissionService permissions,
        IValidator<PayrollDecisionRequest> validator)
        : base(permissions)
    {
        _approval = approval;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollApproval, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmPayrollApproval, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollApproval, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken) =>
        Json(await _approval.GetRunsAsync(status, payYear, payMonth, branchId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollApproval, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _approval.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollApproval, CrudAction.Update)]
    public async Task<IActionResult> Approve(
        Guid id,
        PayrollDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var approved = await _approval.ApproveAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Payroll run approved.", data = approved });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollApproval, CrudAction.Update)]
    public async Task<IActionResult> Reject(
        Guid id,
        PayrollDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var rejected = await _approval.RejectAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Payroll run rejected.", data = rejected });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
