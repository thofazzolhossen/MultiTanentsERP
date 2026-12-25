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
public sealed class PayrollReviewController : PayrollControllerBase
{
    private readonly IPayrollReviewService _review;
    private readonly IValidator<PayrollDecisionRequest> _validator;

    public PayrollReviewController(
        IPayrollReviewService review,
        IPermissionService permissions,
        IValidator<PayrollDecisionRequest> validator)
        : base(permissions)
    {
        _review = review;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollReview, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmPayrollReview, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollReview, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken) =>
        Json(await _review.GetRunsAsync(status, payYear, payMonth, branchId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollReview, CrudAction.Read)]
    public async Task<IActionResult> Lines(Guid? runId, CancellationToken cancellationToken) =>
        Json(await _review.GetLinesAsync(runId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollReview, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _review.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollReview, CrudAction.Update)]
    public async Task<IActionResult> Verify(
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
            var reviewed = await _review.VerifyAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Payroll run reviewed and verified.", data = reviewed });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
