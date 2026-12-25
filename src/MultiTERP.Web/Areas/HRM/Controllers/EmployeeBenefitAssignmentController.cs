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
public sealed class EmployeeBenefitAssignmentController : PayrollControllerBase
{
    private readonly IEmployeeBenefitAssignmentService _assignments;
    private readonly IValidator<EmployeeBenefitAssignmentRequest> _validator;

    public EmployeeBenefitAssignmentController(
        IEmployeeBenefitAssignmentService assignments,
        IPermissionService permissions,
        IValidator<EmployeeBenefitAssignmentRequest> validator)
        : base(permissions)
    {
        _assignments = assignments;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeBenefitAssignment, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmEmployeeBenefitAssignment, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeBenefitAssignment, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? branchId,
        string? benefitType,
        string? status,
        string? search,
        CancellationToken cancellationToken) =>
        Json(await _assignments.GetAllAsync(branchId, benefitType, status, search, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeBenefitAssignment, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _assignments.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeBenefitAssignment, CrudAction.Create)]
    public async Task<IActionResult> Create(EmployeeBenefitAssignmentRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _assignments.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Employee benefit assigned.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeBenefitAssignment, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, EmployeeBenefitAssignmentRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _assignments.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Employee benefit updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeBenefitAssignment, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _assignments.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Employee benefit deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
