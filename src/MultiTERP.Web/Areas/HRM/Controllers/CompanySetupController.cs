using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class CompanySetupController : BaseController
{
    private readonly ICompanySetupService _companySetup;
    private readonly IPermissionService _permissions;
    private readonly IValidator<CompanySetupRequest> _validator;

    public CompanySetupController(
        ICompanySetupService companySetup,
        IPermissionService permissions,
        IValidator<CompanySetupRequest> validator)
    {
        _companySetup = companySetup;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmCompanySetup, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmCompanySetup, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmCompanySetup, CrudAction.Update);

        var company = await _companySetup.GetAsync(cancellationToken);
        return View(company);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmCompanySetup, CrudAction.Read)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var company = await _companySetup.GetAsync(cancellationToken);
        return Json(new { success = true, data = company });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmCompanySetup, CrudAction.Create)]
    public async Task<IActionResult> Create(
        CompanySetupRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var created = await _companySetup.CreateAsync(request, cancellationToken);
        return Json(new
        {
            success = true,
            message = "Company setup created.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmCompanySetup, CrudAction.Update)]
    public async Task<IActionResult> Update(
        CompanySetupRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        await _companySetup.UpdateAsync(request, cancellationToken);
        return Json(new { success = true, message = "Company setup updated." });
    }

    private IActionResult ValidationError()
    {
        var errors = ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray());

        return BadRequest(new
        {
            success = false,
            message = "Please fix the highlighted fields.",
            errors
        });
    }
}
