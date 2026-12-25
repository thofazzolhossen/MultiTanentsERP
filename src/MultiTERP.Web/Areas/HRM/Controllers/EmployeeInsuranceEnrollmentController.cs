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
public sealed class EmployeeInsuranceEnrollmentController : PayrollControllerBase
{
    private readonly IEmployeeInsuranceEnrollmentService _enrollments;
    private readonly IValidator<EmployeeInsuranceEnrollmentRequest> _validator;

    public EmployeeInsuranceEnrollmentController(
        IEmployeeInsuranceEnrollmentService enrollments,
        IPermissionService permissions,
        IValidator<EmployeeInsuranceEnrollmentRequest> validator)
        : base(permissions)
    {
        _enrollments = enrollments;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeInsuranceEnrollment, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmEmployeeInsuranceEnrollment, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeInsuranceEnrollment, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? branchId,
        Guid? policyId,
        string? status,
        string? search,
        CancellationToken cancellationToken) =>
        Json(await _enrollments.GetAllAsync(branchId, policyId, status, search, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeInsuranceEnrollment, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _enrollments.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeInsuranceEnrollment, CrudAction.Create)]
    public async Task<IActionResult> Create(EmployeeInsuranceEnrollmentRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _enrollments.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Insurance enrollment created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeInsuranceEnrollment, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, EmployeeInsuranceEnrollmentRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _enrollments.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Insurance enrollment updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeInsuranceEnrollment, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _enrollments.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Insurance enrollment deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeInsuranceEnrollment, CrudAction.Update)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var approved = await _enrollments.ApproveAsync(id, cancellationToken);
            return Json(new { success = true, message = "Insurance enrollment approved.", data = approved });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeInsuranceEnrollment, CrudAction.Update)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var cancelled = await _enrollments.CancelAsync(id, cancellationToken);
            return Json(new { success = true, message = "Insurance enrollment cancelled.", data = cancelled });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
