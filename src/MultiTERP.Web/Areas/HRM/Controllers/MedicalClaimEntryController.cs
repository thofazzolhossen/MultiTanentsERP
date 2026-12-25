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
public sealed class MedicalClaimEntryController : PayrollControllerBase
{
    private readonly IMedicalClaimEntryService _claims;
    private readonly IValidator<MedicalClaimEntryRequest> _validator;

    public MedicalClaimEntryController(
        IMedicalClaimEntryService claims,
        IPermissionService permissions,
        IValidator<MedicalClaimEntryRequest> validator)
        : base(permissions)
    {
        _claims = claims;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmMedicalClaimEntry, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmMedicalClaimEntry, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmMedicalClaimEntry, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? claimYear,
        Guid? branchId,
        Guid? employeeId,
        Guid? benefitId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _claims.GetAllAsync(claimYear, branchId, employeeId, benefitId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmMedicalClaimEntry, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _claims.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmMedicalClaimEntry, CrudAction.Create)]
    public async Task<IActionResult> Create(MedicalClaimEntryRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _claims.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Medical claim created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmMedicalClaimEntry, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, MedicalClaimEntryRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _claims.UpdateAsync(id, request, cancellationToken);
            return Json(new { success = true, message = "Medical claim updated." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmMedicalClaimEntry, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _claims.DeleteAsync(id, cancellationToken);
            return Json(new { success = true, message = "Medical claim deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
