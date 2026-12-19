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
using MultiTERP.Web.Services;

namespace MultiTERP.Web.Areas.Administration.Controllers;

[Area("Administration")]
[Authorize(Policy = AppPolicies.HostOnly)]
public sealed class TenantsController : BaseController
{
    private const string ImageFolder = "tenant";

    private readonly ITenantManagementService _tenants;
    private readonly IValidator<CreateTenantRequest> _createValidator;
    private readonly IValidator<UpdateTenantRequest> _updateValidator;
    private readonly IImageStorageService _images;

    public TenantsController(
        ITenantManagementService tenants,
        IValidator<CreateTenantRequest> createValidator,
        IValidator<UpdateTenantRequest> updateValidator,
        IImageStorageService images)
    {
        _tenants = tenants;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _images = images;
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
    public async Task<IActionResult> Create(
        CreateTenantRequest model,
        IFormFile? logoFile,
        IFormFile? adminProfileImageFile,
        CancellationToken cancellationToken)
    {
        model.LogoPath = null;
        model.AdminProfileImagePath = null;

        var logoError = _images.Validate(logoFile);
        if (logoError is not null)
        {
            ModelState.AddModelError(nameof(CreateTenantRequest.LogoPath), logoError);
        }

        var adminImageError = _images.Validate(adminProfileImageFile);
        if (adminImageError is not null)
        {
            ModelState.AddModelError(nameof(CreateTenantRequest.AdminProfileImagePath), adminImageError);
        }

        if (!await ValidateAsync(_createValidator, model, cancellationToken) ||
            logoError is not null ||
            adminImageError is not null)
        {
            ViewBag.Modules = ModuleCatalog.TenantModules;
            return View(model);
        }

        string? savedLogoPath = null;
        string? savedAdminImagePath = null;
        try
        {
            savedLogoPath = await _images.SaveAsync(logoFile, ImageFolder, cancellationToken);
            savedAdminImagePath = await _images.SaveAsync(adminProfileImageFile, "user", cancellationToken);
            model.LogoPath = savedLogoPath;
            model.AdminProfileImagePath = savedAdminImagePath;

            await _tenants.CreateAsync(model, CurrentUserId, cancellationToken);
            TempData["Success"] = $"Tenant '{model.Name}' created. Share the tenant code '{model.Slug}' with its administrator.";
            return RedirectToAction(nameof(Index));
        }
        catch (ValidationAppException ex)
        {
            _images.Delete(savedLogoPath, ImageFolder);
            _images.Delete(savedAdminImagePath, "user");
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Modules = ModuleCatalog.TenantModules;
            return View(model);
        }
        catch
        {
            _images.Delete(savedLogoPath, ImageFolder);
            _images.Delete(savedAdminImagePath, "user");
            throw;
        }
    }

    [HttpGet]
    [RequirePermission(PageKeys.HostTenants, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var tenant = await _tenants.GetAsync(id, cancellationToken);
        if (tenant is null)
        {
            return NotFound();
        }

        ViewBag.CurrentLogoPath = tenant.LogoPath;
        return View(new UpdateTenantRequest
        {
            Id = tenant.Id,
            Name = tenant.Name,
            Slug = tenant.Slug,
            Plan = tenant.Plan
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HostTenants, CrudAction.Update)]
    public async Task<IActionResult> Edit(
        UpdateTenantRequest model,
        IFormFile? logoFile,
        CancellationToken cancellationToken)
    {
        var existing = await _tenants.GetAsync(model.Id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        ViewBag.CurrentLogoPath = existing.LogoPath;
        model.LogoPath = null;

        var imageError = _images.Validate(logoFile);
        if (imageError is not null)
        {
            ModelState.AddModelError(nameof(UpdateTenantRequest.LogoPath), imageError);
        }

        if (!await ValidateAsync(_updateValidator, model, cancellationToken) || imageError is not null)
        {
            return View(model);
        }

        string? savedLogoPath = null;
        try
        {
            savedLogoPath = await _images.SaveAsync(logoFile, ImageFolder, cancellationToken);
            model.LogoPath = savedLogoPath;

            await _tenants.UpdateAsync(model, CurrentUserId, cancellationToken);

            if (!string.IsNullOrWhiteSpace(savedLogoPath) &&
                !string.Equals(savedLogoPath, existing.LogoPath, StringComparison.OrdinalIgnoreCase))
            {
                _images.Delete(existing.LogoPath, ImageFolder);
            }

            TempData["Success"] = $"Tenant '{model.Name}' updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (ValidationAppException ex)
        {
            _images.Delete(savedLogoPath, ImageFolder);
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch
        {
            _images.Delete(savedLogoPath, ImageFolder);
            throw;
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
