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
public sealed class MedicalClaimApprovalController : PayrollControllerBase
{
    private readonly IMedicalClaimApprovalService _claims;
    private readonly IValidator<MedicalClaimDecisionRequest> _decisionValidator;
    private readonly IValidator<MedicalClaimPaymentRequest> _paymentValidator;

    public MedicalClaimApprovalController(
        IMedicalClaimApprovalService claims,
        IPermissionService permissions,
        IValidator<MedicalClaimDecisionRequest> decisionValidator,
        IValidator<MedicalClaimPaymentRequest> paymentValidator)
        : base(permissions)
    {
        _claims = claims;
        _decisionValidator = decisionValidator;
        _paymentValidator = paymentValidator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmMedicalClaimApproval, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmMedicalClaimApproval, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmMedicalClaimApproval, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? claimYear,
        Guid? branchId,
        Guid? employeeId,
        Guid? benefitId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _claims.GetAllAsync(claimYear, branchId, employeeId, benefitId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmMedicalClaimApproval, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _claims.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmMedicalClaimApproval, CrudAction.Update)]
    public async Task<IActionResult> Approve(Guid id, MedicalClaimDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_decisionValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var approved = await _claims.ApproveAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Medical claim approved.", data = approved });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmMedicalClaimApproval, CrudAction.Update)]
    public async Task<IActionResult> Reject(Guid id, MedicalClaimDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_decisionValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var rejected = await _claims.RejectAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Medical claim rejected.", data = rejected });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmMedicalClaimApproval, CrudAction.Update)]
    public async Task<IActionResult> MarkPaid(Guid id, MedicalClaimPaymentRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_paymentValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var paid = await _claims.MarkPaidAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Medical claim marked as paid.", data = paid });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
