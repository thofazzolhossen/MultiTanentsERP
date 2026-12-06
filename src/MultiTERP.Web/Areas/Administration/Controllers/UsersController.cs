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
[Authorize]
[RequireModule(ModuleKeys.Administration)]
public sealed class UsersController : BaseController
{
    private readonly IUserManagementService _users;
    private readonly IValidator<CreateTenantUserRequest> _validator;

    public UsersController(IUserManagementService users, IValidator<CreateTenantUserRequest> validator)
    {
        _users = users;
        _validator = validator;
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
    public async Task<IActionResult> Create(CreateTenantUserRequest model, CancellationToken cancellationToken)
    {
        if (CurrentTenantId is not Guid tenantId)
        {
            return RedirectToAction("Index", "Tenants", new { area = "Administration" });
        }

        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            return View(model);
        }

        try
        {
            await _users.CreateUserAsync(tenantId, model, CurrentUserId, cancellationToken);
            TempData["Success"] = $"User '{model.Email}' created.";
            return RedirectToAction(nameof(Index));
        }
        catch (ValidationAppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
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
