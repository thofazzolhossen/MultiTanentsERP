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
public sealed class PayrollPolicyRuleController : PayrollControllerBase
{
    private readonly IPayrollPolicyRuleService _policies;
    private readonly IValidator<PayrollPolicyRuleRequest> _validator;

    public PayrollPolicyRuleController(
        IPayrollPolicyRuleService policies,
        IPermissionService permissions,
        IValidator<PayrollPolicyRuleRequest> validator)
        : base(permissions)
    {
        _policies = policies;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollPolicyRule, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmPayrollPolicyRule, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollPolicyRule, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Json(await _policies.GetAllAsync(cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollPolicyRule, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _policies.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollPolicyRule, CrudAction.Create)]
    public async Task<IActionResult> Create(PayrollPolicyRuleRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _policies.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Payroll policy created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollPolicyRule, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        PayrollPolicyRuleRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _policies.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Payroll policy updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollPolicyRule, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _policies.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Payroll policy deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
