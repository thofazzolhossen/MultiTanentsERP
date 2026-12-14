using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Automation;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.Automation.Controllers;

[Area("Automation")]
[Authorize]
[RequireModule(ModuleKeys.Automation)]
public sealed class GoogleSheetController : BaseController
{
    private readonly IAutomationSheetService _sheet;
    private readonly IPermissionService _permissions;
    private readonly IValidator<AutomationSheetSettingsRequest> _validator;

    public GoogleSheetController(
        IAutomationSheetService sheet,
        IPermissionService permissions,
        IValidator<AutomationSheetSettingsRequest> validator)
    {
        _sheet = sheet;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.AutomationGoogleSheet, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.AutomationGoogleSheet, CrudAction.Update);
        ViewBag.CanViewCrmLeads = snapshot.Can(PageKeys.CrmLeads, CrudAction.Read);

        return View("GoogleSheetIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.AutomationGoogleSheet, CrudAction.Read)]
    public async Task<IActionResult> Settings(CancellationToken cancellationToken)
    {
        var settings = await _sheet.GetSettingsAsync(cancellationToken);

        return Json(new
        {
            settings,
            ingestUrl = IngestUrlFor(settings),
            serverTimeUtc = DateTime.UtcNow
        });
    }

    [HttpGet]
    [RequirePermission(PageKeys.AutomationGoogleSheet, CrudAction.Read)]
    public async Task<IActionResult> List(int take = 100, CancellationToken cancellationToken = default)
    {
        var rows = await _sheet.GetEventsAsync(take, cancellationToken);
        return Json(rows);
    }

    [HttpPost]
    [RequirePermission(PageKeys.AutomationGoogleSheet, CrudAction.Update)]
    public async Task<IActionResult> Save(
        AutomationSheetSettingsRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var settings = await _sheet.SaveSettingsAsync(request, cancellationToken);

        return Json(new
        {
            success = true,
            message = "Automation settings saved.",
            settings
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.AutomationGoogleSheet, CrudAction.Update)]
    public async Task<IActionResult> GenerateKey(CancellationToken cancellationToken)
    {
        var key = await _sheet.GenerateKeyAsync(cancellationToken);

        return Json(new
        {
            success = true,
            message = "New API key generated. Copy it now - it is only shown once.",
            data = key
        });
    }

    private string IngestUrl =>
        $"{Request.Scheme}://{Request.Host}{Url.Content("~/api/automation/sheet/leads")}";

    private string IngestUrlFor(AutomationSheetSettingsDto settings) =>
        string.IsNullOrWhiteSpace(settings.PublicBaseUrl)
            ? IngestUrl
            : settings.PublicBaseUrl.TrimEnd('/') + Url.Content("~/api/automation/sheet/leads");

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
