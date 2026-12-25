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
public sealed class InsuranceClaimController : PayrollControllerBase
{
    private readonly IInsuranceClaimService _claims;
    private readonly IValidator<InsuranceClaimRequest> _validator;
    private readonly IValidator<InsuranceClaimDecisionRequest> _decisionValidator;
    private readonly IValidator<InsuranceClaimSettlementRequest> _settlementValidator;

    public InsuranceClaimController(
        IInsuranceClaimService claims,
        IPermissionService permissions,
        IValidator<InsuranceClaimRequest> validator,
        IValidator<InsuranceClaimDecisionRequest> decisionValidator,
        IValidator<InsuranceClaimSettlementRequest> settlementValidator)
        : base(permissions)
    {
        _claims = claims;
        _validator = validator;
        _decisionValidator = decisionValidator;
        _settlementValidator = settlementValidator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmInsuranceClaim, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmInsuranceClaim, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmInsuranceClaim, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        Guid? branchId,
        Guid? employeeId,
        string? claimType,
        string? search,
        CancellationToken cancellationToken) =>
        Json(await _claims.GetAllAsync(status, branchId, employeeId, claimType, search, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmInsuranceClaim, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _claims.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmInsuranceClaim, CrudAction.Create)]
    public async Task<IActionResult> Create(InsuranceClaimRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _claims.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Insurance claim created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmInsuranceClaim, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, InsuranceClaimRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _claims.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Insurance claim updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmInsuranceClaim, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _claims.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Insurance claim deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmInsuranceClaim, CrudAction.Update)]
    public async Task<IActionResult> Approve(Guid id, InsuranceClaimDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_decisionValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var approved = await _claims.ApproveAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Insurance claim approved.", data = approved });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmInsuranceClaim, CrudAction.Update)]
    public async Task<IActionResult> Reject(Guid id, InsuranceClaimDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_decisionValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var rejected = await _claims.RejectAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Insurance claim rejected.", data = rejected });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmInsuranceClaim, CrudAction.Update)]
    public async Task<IActionResult> Settle(Guid id, InsuranceClaimSettlementRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_settlementValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var settled = await _claims.SettleAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Insurance claim settled.", data = settled });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
