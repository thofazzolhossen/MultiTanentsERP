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
public sealed class WelfareAssistanceApprovalController : PayrollControllerBase
{
    private readonly IWelfareAssistanceApprovalService _requests;
    private readonly IValidator<WelfareRequestDecisionRequest> _decisionValidator;
    private readonly IValidator<WelfareRequestDisbursementRequest> _disbursementValidator;

    public WelfareAssistanceApprovalController(
        IWelfareAssistanceApprovalService requests,
        IPermissionService permissions,
        IValidator<WelfareRequestDecisionRequest> decisionValidator,
        IValidator<WelfareRequestDisbursementRequest> disbursementValidator)
        : base(permissions)
    {
        _requests = requests;
        _decisionValidator = decisionValidator;
        _disbursementValidator = disbursementValidator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmWelfareAssistanceApproval, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmWelfareAssistanceApproval, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmWelfareAssistanceApproval, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? year,
        Guid? branchId,
        Guid? employeeId,
        Guid? fundId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _requests.GetAllAsync(year, branchId, employeeId, fundId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmWelfareAssistanceApproval, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _requests.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmWelfareAssistanceApproval, CrudAction.Update)]
    public async Task<IActionResult> Approve(Guid id, WelfareRequestDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_decisionValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var approved = await _requests.ApproveAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Welfare request approved.", data = approved });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmWelfareAssistanceApproval, CrudAction.Update)]
    public async Task<IActionResult> Reject(Guid id, WelfareRequestDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_decisionValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var rejected = await _requests.RejectAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Welfare request rejected.", data = rejected });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmWelfareAssistanceApproval, CrudAction.Update)]
    public async Task<IActionResult> Disburse(Guid id, WelfareRequestDisbursementRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_disbursementValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var disbursed = await _requests.DisburseAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Welfare assistance disbursed.", data = disbursed });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
