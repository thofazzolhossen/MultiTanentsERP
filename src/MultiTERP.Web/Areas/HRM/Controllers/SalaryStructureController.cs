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
public sealed class SalaryStructureController : PayrollControllerBase
{
    private readonly ISalaryStructureService _structures;
    private readonly IValidator<SalaryStructureRequest> _validator;

    public SalaryStructureController(
        ISalaryStructureService structures,
        IPermissionService permissions,
        IValidator<SalaryStructureRequest> validator)
        : base(permissions)
    {
        _structures = structures;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmSalaryStructure, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmSalaryStructure, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmSalaryStructure, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Json(await _structures.GetAllAsync(cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmSalaryStructure, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _structures.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmSalaryStructure, CrudAction.Create)]
    public async Task<IActionResult> Create(SalaryStructureRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _structures.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Salary structure created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmSalaryStructure, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, SalaryStructureRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _structures.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Salary structure updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmSalaryStructure, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _structures.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Salary structure deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
