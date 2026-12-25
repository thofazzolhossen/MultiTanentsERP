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
public sealed class EmployeePfContributionController : PayrollControllerBase
{
    private readonly IEmployeePfContributionService _contributions;
    private readonly IValidator<EmployeePfContributionRequest> _validator;

    public EmployeePfContributionController(
        IEmployeePfContributionService contributions,
        IPermissionService permissions,
        IValidator<EmployeePfContributionRequest> validator)
        : base(permissions)
    {
        _contributions = contributions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeePfContribution, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmEmployeePfContribution, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeePfContribution, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _contributions.GetAllAsync(payYear, payMonth, branchId, employeeId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeePfContribution, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _contributions.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeePfContribution, CrudAction.Create)]
    public async Task<IActionResult> Create(EmployeePfContributionRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _contributions.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "PF contribution recorded.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeePfContribution, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, EmployeePfContributionRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _contributions.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "PF contribution updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeePfContribution, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _contributions.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "PF contribution deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
