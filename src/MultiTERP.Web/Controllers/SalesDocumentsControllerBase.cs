using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Shared.Constants;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;

namespace MultiTERP.Web.Controllers;

/// <summary>
/// Shared endpoints for proposal and quotation pages. Each flavour gets its own
/// thin controller so the page key, module and route stay explicit in the MVC layer.
/// </summary>
public abstract class SalesDocumentsControllerBase : BaseController
{
    private readonly ISalesDocumentsService _documents;
    private readonly IPermissionService _permissions;
    private readonly IValidator<SalesDocumentRequest> _validator;

    protected SalesDocumentsControllerBase(
        ISalesDocumentsService documents,
        IPermissionService permissions,
        IValidator<SalesDocumentRequest> validator)
    {
        _documents = documents;
        _permissions = permissions;
        _validator = validator;
    }

    protected abstract SalesDocumentType DocumentType { get; }
    protected abstract string PageKey { get; }

    protected async Task<IActionResult> IndexCore(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        var page = await _documents.GetPageAsync(DocumentType, cancellationToken);
        return View("SalesDocumentsIndex", page);
    }

    protected async Task<IActionResult> ListCore(CancellationToken cancellationToken)
    {
        var documents = await _documents.GetAllAsync(DocumentType, cancellationToken);
        return Json(documents);
    }

    protected async Task<IActionResult> GetCore(Guid id, CancellationToken cancellationToken)
    {
        var document = await _documents.GetAsync(DocumentType, id, cancellationToken);
        return document is null ? NotFound() : Json(document);
    }

    protected async Task<IActionResult> SummaryCore(CancellationToken cancellationToken)
    {
        var summary = await _documents.GetSummaryAsync(DocumentType, cancellationToken);
        return Json(summary);
    }

    protected async Task<IActionResult> CreateCore(
        SalesDocumentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        SalesDocumentDto created;
        try
        {
            created = await _documents.CreateAsync(DocumentType, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            ModelState.AddModelError(nameof(request.LeadId), string.Join(" ", exception.Errors));
            return ValidationError();
        }

        return Json(new
        {
            success = true,
            message = $"{DocumentType.ToLabel()} {created.DocumentNumber} saved.",
            data = created
        });
    }

    protected async Task<IActionResult> UpdateCore(
        Guid id,
        SalesDocumentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _documents.UpdateAsync(DocumentType, id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            ModelState.AddModelError(nameof(request.LeadId), string.Join(" ", exception.Errors));
            return ValidationError();
        }

        return Json(new { success = true, message = $"{DocumentType.ToLabel()} updated." });
    }

    protected async Task<IActionResult> DeleteCore(Guid id, CancellationToken cancellationToken)
    {
        await _documents.DeleteAsync(DocumentType, id, cancellationToken);
        return Json(new { success = true, message = $"{DocumentType.ToLabel()} deleted." });
    }

    protected async Task<IActionResult> DownloadCore(Guid id, CancellationToken cancellationToken)
    {
        var file = await _documents.DownloadPdfAsync(DocumentType, id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    protected async Task<IActionResult> SendCore(
        Guid id,
        SendSalesDocumentRequest request,
        CancellationToken cancellationToken)
    {
        SalesDocumentSendResultDto result;
        try
        {
            result = await _documents.SendAsync(DocumentType, id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            ModelState.AddModelError("Recipient", string.Join(" ", exception.Errors));
            return ValidationError();
        }

        return Json(new
        {
            success = true,
            delivered = result.Delivered,
            manualAction = result.ManualAction,
            message = result.Message,
            data = result
        });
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

        ViewBag.CanCreate = snapshot.Can(PageKey, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKey, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKey, CrudAction.Delete);
        ViewBag.CanSend = snapshot.Can(PageKey, CrudAction.Update);
        ViewBag.CanOrder = DocumentType == SalesDocumentType.Quotation &&
            snapshot.Can(PageKeys.SalesOrders, CrudAction.Create);
    }
}
