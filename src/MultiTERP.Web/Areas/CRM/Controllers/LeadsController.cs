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
public sealed class LeadsController : BaseController
{
    private const long MaxUploadBytes = 10 * 1024 * 1024;
    private static readonly string[] AllowedUploadExtensions = { ".xls", ".xlsx" };

    private readonly ICrmLeadsService _leads;
    private readonly ICrmLeadsImportService _import;
    private readonly IPermissionService _permissions;
    private readonly IValidator<CrmLeadsRequest> _validator;

    public LeadsController(
        ICrmLeadsService leads,
        ICrmLeadsImportService import,
        IPermissionService permissions,
        IValidator<CrmLeadsRequest> validator)
    {
        _leads = leads;
        _import = import;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("LeadsIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var rows = await _leads.GetAllAsync(cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Read)]
    public async Task<IActionResult> Options(CancellationToken cancellationToken)
    {
        var options = await _leads.GetOptionsAsync(cancellationToken);
        return Json(options);
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Create)]
    public async Task<IActionResult> Create(
        CrmLeadsRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var created = await _leads.CreateAsync(request, cancellationToken);
        return Json(new
        {
            success = true,
            message = "Lead created.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        CrmLeadsRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        await _leads.UpdateAsync(id, request, cancellationToken);
        return Json(new { success = true, message = "Lead updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Update)]
    public async Task<IActionResult> ConvertToDeal(Guid id, CancellationToken cancellationToken)
    {
        var deal = await _leads.ConvertToDealAsync(id, cancellationToken);
        return Json(new
        {
            success = true,
            message = "Lead moved to deals.",
            data = new { deal.Id }
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _leads.DeleteAsync(id, cancellationToken);
        return Json(new { success = true, message = "Lead deleted." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Create)]
    [RequestSizeLimit(MaxUploadBytes)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new
            {
                success = false,
                message = "Choose an Excel file to upload."
            });
        }

        if (file.Length > MaxUploadBytes)
        {
            return BadRequest(new
            {
                success = false,
                message = "The file is too large. Upload a file smaller than 10 MB."
            });
        }

        var extension = Path.GetExtension(file.FileName);
        if (!AllowedUploadExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                success = false,
                message = "Upload an Excel file with the .xls or .xlsx extension."
            });
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await _import.ImportAsync(stream, cancellationToken);

            return Json(new
            {
                success = result.Success,
                message = result.Message,
                totalRows = result.TotalRows,
                imported = result.Imported,
                skipped = result.Skipped,
                errors = result.Errors
            });
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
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

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.CrmLeads, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.CrmLeads, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.CrmLeads, CrudAction.Delete);
        ViewBag.CanViewDetails = snapshot.Can(PageKeys.CrmLeadDetails, CrudAction.Read);
        ViewBag.CanSendToDeals = snapshot.Can(PageKeys.CrmLeads, CrudAction.Update)
            && snapshot.Can(PageKeys.CrmDeals, CrudAction.Read);
    }
}
