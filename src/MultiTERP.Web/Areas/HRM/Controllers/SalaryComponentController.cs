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
public sealed class SalaryComponentController : PayrollControllerBase
{
    private readonly ISalaryComponentService _components;
    private readonly IValidator<SalaryComponentRequest> _validator;

    public SalaryComponentController(
        ISalaryComponentService components,
        IPermissionService permissions,
        IValidator<SalaryComponentRequest> validator)
        : base(permissions)
    {
        _components = components;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmSalaryComponent, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmSalaryComponent, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmSalaryComponent, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Json(await _components.GetAllAsync(cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmSalaryComponent, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _components.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmSalaryComponent, CrudAction.Create)]
    public async Task<IActionResult> Create(SalaryComponentRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _components.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Salary component created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmSalaryComponent, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, SalaryComponentRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _components.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Salary component updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmSalaryComponent, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _components.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Salary component deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
