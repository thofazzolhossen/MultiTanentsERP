using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.CRM.Controllers;

[Area("CRM")]
[Authorize]
[RequireModule(ModuleKeys.Crm)]
public sealed class ServicesController : BaseController
{
    private readonly IServicesService _services;
    private readonly IPermissionService _permissions;
    private readonly IValidator<ServicesRequest> _validator;

    public ServicesController(
        IServicesService services,
        IPermissionService permissions,
        IValidator<ServicesRequest> validator)
    {
        _services = services;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmServices, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("ServicesIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmServices, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var services = await _services.GetAllAsync(cancellationToken);
        return Json(services);
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmServices, CrudAction.Create)]
    public async Task<IActionResult> Create(
        ServicesRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var created = await _services.CreateAsync(request, cancellationToken);
        return Json(new
        {
            success = true,
            message = "Service created.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmServices, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        ServicesRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        await _services.UpdateAsync(id, request, cancellationToken);
        return Json(new { success = true, message = "Service updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmServices, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _services.DeleteAsync(id, cancellationToken);
        return Json(new { success = true, message = "Service deleted." });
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

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.CrmServices, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.CrmServices, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.CrmServices, CrudAction.Delete);
    }
}
