using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Administration.DTOs;
using MultiTERP.Application.Administration.Interfaces;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Shared.Constants;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.Administration.Controllers;

[Area("Administration")]
[Authorize(Policy = AppPolicies.HostOnly)]
public sealed class TenantsController : BaseController
{
    private readonly ITenantManagementService _tenants;
    private readonly IValidator<CreateTenantRequest> _createValidator;

    public TenantsController(
        ITenantManagementService tenants,
        IValidator<CreateTenantRequest> createValidator)
    {
        _tenants = tenants;
        _createValidator = createValidator;
    }

    [RequirePermission(PageKeys.HostTenants, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var tenants = await _tenants.GetAllAsync(cancellationToken);
        return View(tenants);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HostTenants, CrudAction.Create)]
    public IActionResult Create()
    {
        var model = new CreateTenantRequest
        {
            EnabledModules = ModuleCatalog.TenantModules.Select(m => m.Key).ToList()
        };

        ViewBag.Modules = ModuleCatalog.TenantModules;
        return View(model);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HostTenants, CrudAction.Create)]
    public async Task<IActionResult> Create(CreateTenantRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_createValidator, model, cancellationToken))
        {
            ViewBag.Modules = ModuleCatalog.TenantModules;
            return View(model);
        }

        try
        {
            await _tenants.CreateAsync(model, CurrentUserId, cancellationToken);
            TempData["Success"] = $"Tenant '{model.Name}' created. Share the tenant code '{model.Slug}' with its administrator.";
            return RedirectToAction(nameof(Index));
        }
        catch (ValidationAppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Modules = ModuleCatalog.TenantModules;
            return View(model);
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HostTenants, CrudAction.Update)]
    public async Task<IActionResult> SetActive(Guid id, bool active, CancellationToken cancellationToken)
    {
        await _tenants.SetActiveAsync(id, active, CurrentUserId, cancellationToken);
        TempData["Success"] = active ? "Tenant activated." : "Tenant suspended.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [RequirePermission(PageKeys.HostTenants, CrudAction.Read)]
    public async Task<IActionResult> Access(Guid id, CancellationToken cancellationToken)
    {
        var access = await _tenants.GetAccessAsync(id, cancellationToken);
        return View(access);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HostTenants, CrudAction.Update)]
    public async Task<IActionResult> Access(SaveTenantAccessRequest model, CancellationToken cancellationToken)
    {
        await _tenants.SaveAccessAsync(model, CurrentUserId, cancellationToken);
        TempData["Success"] = "Tenant module and page access saved.";
        return RedirectToAction(nameof(Access), new { id = model.TenantId });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HostTenants, CrudAction.Update)]
    public async Task<IActionResult> ApplyModule(string moduleKey, bool enabled, CancellationToken cancellationToken)
    {
        await _tenants.ApplyModuleToAllTenantsAsync(moduleKey, enabled, CurrentUserId, cancellationToken);
        TempData["Success"] = $"Module '{moduleKey}' {(enabled ? "enabled" : "disabled")} for all active tenants.";
        return RedirectToAction(nameof(Index));
    }
}
