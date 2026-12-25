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
public sealed class SalaryIncrementController : PayrollControllerBase
{
    private readonly ISalaryIncrementService _increments;
    private readonly IValidator<SalaryIncrementAdjustmentRequest> _validator;

    public SalaryIncrementController(
        ISalaryIncrementService increments,
        IPermissionService permissions,
        IValidator<SalaryIncrementAdjustmentRequest> validator)
        : base(permissions)
    {
        _increments = increments;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmSalaryIncrement, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmSalaryIncrement, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmSalaryIncrement, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken) =>
        Json(await _increments.GetAllAsync(branchId, employeeId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmSalaryIncrement, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _increments.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmSalaryIncrement, CrudAction.Create)]
    public async Task<IActionResult> Create(
        SalaryIncrementAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _increments.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Salary increment recorded.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmSalaryIncrement, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        SalaryIncrementAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _increments.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Salary increment updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmSalaryIncrement, CrudAction.Update)]
    public async Task<IActionResult> Apply(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var applied = await _increments.ApplyAsync(id, cancellationToken);
            return Json(new { success = true, message = "Salary increment applied to the employee.", data = applied });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmSalaryIncrement, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _increments.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Salary increment deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
