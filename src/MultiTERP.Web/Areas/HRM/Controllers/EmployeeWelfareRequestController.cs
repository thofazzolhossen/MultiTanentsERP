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
public sealed class EmployeeWelfareRequestController : PayrollControllerBase
{
    private readonly IEmployeeWelfareRequestService _requests;
    private readonly IValidator<EmployeeWelfareRequestInput> _validator;

    public EmployeeWelfareRequestController(
        IEmployeeWelfareRequestService requests,
        IPermissionService permissions,
        IValidator<EmployeeWelfareRequestInput> validator)
        : base(permissions)
    {
        _requests = requests;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeWelfareRequest, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmEmployeeWelfareRequest, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeWelfareRequest, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? year,
        Guid? branchId,
        Guid? employeeId,
        Guid? fundId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _requests.GetAllAsync(year, branchId, employeeId, fundId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeWelfareRequest, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _requests.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeWelfareRequest, CrudAction.Create)]
    public async Task<IActionResult> Create(EmployeeWelfareRequestInput input, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, input, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _requests.CreateAsync(input, cancellationToken);
            return Json(new { success = true, message = "Welfare request created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeWelfareRequest, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, EmployeeWelfareRequestInput input, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, input, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _requests.UpdateAsync(id, input, cancellationToken);
            return Json(new { success = true, message = "Welfare request updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeWelfareRequest, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _requests.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Welfare request deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
