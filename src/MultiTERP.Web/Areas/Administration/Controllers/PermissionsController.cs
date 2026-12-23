using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Administration.DTOs;
using MultiTERP.Application.Administration.Interfaces;
using MultiTERP.Application.Common.Models;
using MultiTERP.Shared.Constants;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;
using MultiTERP.Web.Models;

namespace MultiTERP.Web.Areas.Administration.Controllers;

[Area("Administration")]
[Authorize]
[RequireModule(ModuleKeys.Administration)]
public sealed class PermissionsController : BaseController
{
    private readonly IUserManagementService _users;

    public PermissionsController(IUserManagementService users)
    {
        _users = users;
    }

    [HttpGet]
    [RequirePermission(PageKeys.AdminPermissions, CrudAction.Read)]
    public async Task<IActionResult> Edit(Guid userId, CancellationToken cancellationToken)
    {
        var matrix = await _users.GetPermissionMatrixAsync(CurrentUserId, userId, cancellationToken);

        var model = new PermissionEditViewModel
        {
            UserId = matrix.UserId,
            DisplayName = matrix.DisplayName,
            Email = matrix.Email,
            IsTenantAdmin = matrix.IsTenantAdmin,
            Rows = matrix.Rows.Select(row => new PermissionRowViewModel
            {
                ModuleName = row.ModuleName,
                Section = row.Section,
                Subsection = row.Subsection,
                PageKey = row.PageKey,
                PageName = row.PageName,
                IsAdminOnly = row.IsAdminOnly,
                CanCreate = row.Direct.CanCreate,
                CanRead = row.Direct.CanRead,
                CanUpdate = row.Direct.CanUpdate,
                CanDelete = row.Direct.CanDelete,
                InheritedCreate = row.Inherited.CanCreate,
                InheritedRead = row.Inherited.CanRead,
                InheritedUpdate = row.Inherited.CanUpdate,
                InheritedDelete = row.Inherited.CanDelete,
                EffectiveCreate = row.Effective.CanCreate,
                EffectiveRead = row.Effective.CanRead,
                EffectiveUpdate = row.Effective.CanUpdate,
                EffectiveDelete = row.Effective.CanDelete
            }).ToList()
        };

        return View(model);
    }

    [HttpPost]
    [RequirePermission(PageKeys.AdminPermissions, CrudAction.Update)]
    public async Task<IActionResult> Edit(PermissionEditViewModel model, CancellationToken cancellationToken)
    {
        var request = new SaveUserPermissionsRequest
        {
            UserId = model.UserId,
            Rows = model.Rows
                .Where(r => !string.IsNullOrWhiteSpace(r.PageKey))
                .Select(r => new PagePermissionInput
                {
                    PageKey = r.PageKey,
                    CanCreate = r.CanCreate,
                    CanRead = r.CanRead,
                    CanUpdate = r.CanUpdate,
                    CanDelete = r.CanDelete
                })
                .ToList()
        };

        await _users.SaveUserPermissionsAsync(CurrentUserId, request, cancellationToken);
        TempData["Success"] = $"Permissions updated for {model.Email}.";
        return RedirectToAction("Index", "Users", new { area = "Administration" });
    }
}
