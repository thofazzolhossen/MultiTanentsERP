using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Administration.DTOs;
using MultiTERP.Application.Administration.Interfaces;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.Administration.Controllers;

[Area("Administration")]
[Authorize]
[RequireModule(ModuleKeys.Administration)]
public sealed class DeliverySettingsController : BaseController
{
    private readonly IDeliverySettingsService _settings;
    private readonly IPermissionService _permissions;
    private readonly IValidator<SaveDeliverySettingsRequest> _validator;

    public DeliverySettingsController(
        IDeliverySettingsService settings,
        IPermissionService permissions,
        IValidator<SaveDeliverySettingsRequest> validator)
    {
        _settings = settings;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.AdminDeliverySettings, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (CurrentTenantId is null)
        {
            TempData["Error"] = "Delivery settings are managed per tenant. Open a tenant from the host console.";
            return RedirectToAction("Index", "Tenants", new { area = "Administration" });
        }

        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.AdminDeliverySettings, CrudAction.Update);

        return View("DeliverySettingsIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.AdminDeliverySettings, CrudAction.Read)]
    public async Task<IActionResult> Settings(CancellationToken cancellationToken)
    {
        var settings = await _settings.GetAsync(cancellationToken);
        return Json(settings);
    }

    [HttpPost]
    [RequirePermission(PageKeys.AdminDeliverySettings, CrudAction.Update)]
    public async Task<IActionResult> Save(
        SaveDeliverySettingsRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var settings = await _settings.SaveAsync(request, cancellationToken);

            return Json(new
            {
                success = true,
                message = "Delivery settings saved.",
                settings
            });
        }
        catch (ValidationAppException exception)
        {
            return BadRequest(new
            {
                success = false,
                message = exception.Message
            });
        }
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
