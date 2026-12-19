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
[Authorize]
[RequireModule(ModuleKeys.Administration)]
public sealed class UsersController : BaseController
{
    private const string ImageFolder = "user";

    private readonly IUserManagementService _users;
    private readonly IValidator<CreateTenantUserRequest> _validator;
    private readonly IValidator<UpdateTenantUserRequest> _updateValidator;
    private readonly IImageStorageService _images;

    public UsersController(
        IUserManagementService users,
        IValidator<CreateTenantUserRequest> validator,
        IValidator<UpdateTenantUserRequest> updateValidator,
        IImageStorageService images)
    {
        _users = users;
        _validator = validator;
        _updateValidator = updateValidator;
        _images = images;
    }

    [RequirePermission(PageKeys.AdminUsers, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (CurrentTenantId is not Guid tenantId)
        {
            TempData["Error"] = "Host users manage tenants, not tenant users. Open a tenant from the host console.";
            return RedirectToAction("Index", "Tenants", new { area = "Administration" });
        }

        var users = await _users.GetUsersAsync(tenantId, cancellationToken);
        return View(users);
    }

    [HttpGet]
    [RequirePermission(PageKeys.AdminUsers, CrudAction.Create)]
    public IActionResult Create()
    {
        if (CurrentTenantId is null)
        {
            return RedirectToAction("Index", "Tenants", new { area = "Administration" });
        }

        return View(new CreateTenantUserRequest());
    }

    [HttpPost]
    [RequirePermission(PageKeys.AdminUsers, CrudAction.Create)]
    public async Task<IActionResult> Create(
        CreateTenantUserRequest model,
        IFormFile? profileImageFile,
        CancellationToken cancellationToken)
    {
        if (CurrentTenantId is not Guid tenantId)
        {
            return RedirectToAction("Index", "Tenants", new { area = "Administration" });
        }

        model.ProfileImagePath = null;
        var imageError = _images.Validate(profileImageFile);
        if (imageError is not null)
        {
            ModelState.AddModelError(nameof(CreateTenantUserRequest.ProfileImagePath), imageError);
        }

        if (!await ValidateAsync(_validator, model, cancellationToken) || imageError is not null)
        {
            return View(model);
        }

        string? savedImagePath = null;
        try
        {
            savedImagePath = await _images.SaveAsync(profileImageFile, ImageFolder, cancellationToken);
            model.ProfileImagePath = savedImagePath;

            await _users.CreateUserAsync(tenantId, model, CurrentUserId, cancellationToken);
            TempData["Success"] = $"User '{model.Email}' created.";
            return RedirectToAction(nameof(Index));
        }
        catch (ValidationAppException ex)
        {
            _images.Delete(savedImagePath, ImageFolder);
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch
        {
            _images.Delete(savedImagePath, ImageFolder);
            throw;
        }
    }

    [HttpGet]
    [RequirePermission(PageKeys.AdminUsers, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        if (CurrentTenantId is not Guid tenantId)
        {
            return RedirectToAction("Index", "Tenants", new { area = "Administration" });
        }

        var user = await _users.GetUserAsync(tenantId, id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        ViewBag.CurrentProfileImagePath = user.ProfileImagePath;
        return View(new UpdateTenantUserRequest
        {
            Id = user.Id,
            Email = user.Email,
            DisplayName = user.DisplayName,
            IsTenantAdmin = user.Roles.Any(role =>
                string.Equals(role, SystemRoleNames.TenantAdmin, StringComparison.OrdinalIgnoreCase))
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.AdminUsers, CrudAction.Update)]
    public async Task<IActionResult> Edit(
        UpdateTenantUserRequest model,
        IFormFile? profileImageFile,
        CancellationToken cancellationToken)
    {
        if (CurrentTenantId is not Guid tenantId)
        {
            return RedirectToAction("Index", "Tenants", new { area = "Administration" });
        }

        var existing = await _users.GetUserAsync(tenantId, model.Id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        ViewBag.CurrentProfileImagePath = existing.ProfileImagePath;
        model.ProfileImagePath = null;

        var imageError = _images.Validate(profileImageFile);
        if (imageError is not null)
        {
            ModelState.AddModelError(nameof(UpdateTenantUserRequest.ProfileImagePath), imageError);
        }

        if (!await ValidateAsync(_updateValidator, model, cancellationToken) || imageError is not null)
        {
            return View(model);
        }

        string? savedImagePath = null;
        try
        {
            savedImagePath = await _images.SaveAsync(profileImageFile, ImageFolder, cancellationToken);
            model.ProfileImagePath = savedImagePath;

            await _users.UpdateUserAsync(tenantId, model, CurrentUserId, cancellationToken);

            if (!string.IsNullOrWhiteSpace(savedImagePath) &&
                !string.Equals(savedImagePath, existing.ProfileImagePath, StringComparison.OrdinalIgnoreCase))
            {
                _images.Delete(existing.ProfileImagePath, ImageFolder);
            }

            TempData["Success"] = $"User '{model.Email}' updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (ValidationAppException ex)
        {
            _images.Delete(savedImagePath, ImageFolder);
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch
        {
            _images.Delete(savedImagePath, ImageFolder);
            throw;
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.AdminUsers, CrudAction.Update)]
    public async Task<IActionResult> SetActive(Guid id, bool active, CancellationToken cancellationToken)
    {
        if (CurrentTenantId is Guid tenantId)
        {
            await _users.SetActiveAsync(tenantId, id, active, CurrentUserId, cancellationToken);
            TempData["Success"] = active ? "User activated." : "User deactivated.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [RequirePermission(PageKeys.AdminUsers, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (CurrentTenantId is Guid tenantId)
        {
            await _users.DeleteUserAsync(tenantId, id, CurrentUserId, cancellationToken);
            TempData["Success"] = "User deleted.";
        }

        return RedirectToAction(nameof(Index));
    }
}
