using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;
using MultiTERP.Web.Services;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class LeaveSupportingDocumentController : BaseController
{
    private readonly ILeaveSupportingDocumentService _documents;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeaveSupportingDocumentRequest> _validator;
    private readonly ILeaveDocumentStorage _storage;
    private readonly IApplicationDbContext _db;

    public LeaveSupportingDocumentController(
        ILeaveSupportingDocumentService documents,
        IPermissionService permissions,
        IValidator<LeaveSupportingDocumentRequest> validator,
        ILeaveDocumentStorage storage,
        IApplicationDbContext db)
    {
        _documents = documents;
        _permissions = permissions;
        _validator = validator;
        _storage = storage;
        _db = db;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveSupportingDocument, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveSupportingDocument, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? leaveApplicationId,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _documents.GetAllAsync(
            leaveApplicationId,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveSupportingDocument, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _documents.GetLookupsAsync(cancellationToken);
        var scope = await HrmOrganizationLookups.BuildAsync(_db, cancellationToken);
        scope["applications"] = lookups.Applications;
        return Json(scope);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveSupportingDocument, CrudAction.Create)]
    [RequestSizeLimit(LeaveDocumentStorage.MaxFileBytes + 1024 * 1024)]
    public async Task<IActionResult> Create(
        LeaveSupportingDocumentRequest request,
        IFormFile? documentFile,
        CancellationToken cancellationToken)
    {
        if (documentFile is null || documentFile.Length == 0)
        {
            return ActionError("Choose a supporting document file to upload.");
        }

        var fileError = _storage.Validate(documentFile);
        if (fileError is not null)
        {
            return ActionError(fileError);
        }

        string? savedPath = null;
        try
        {
            savedPath = await _storage.SaveAsync(documentFile, cancellationToken);
            request.DocumentName = Path.GetFileName(documentFile.FileName);
            request.DocumentPath = savedPath;
            request.FileSizeBytes = documentFile.Length;

            if (!await ValidateAsync(_validator, request, cancellationToken))
            {
                _storage.Delete(savedPath);
                return ValidationError();
            }

            var created = await _documents.CreateAsync(request, cancellationToken);
            return Json(new { success = true, message = "Supporting document saved.", data = created });
        }
        catch (ValidationAppException exception)
        {
            _storage.Delete(savedPath);
            return ActionError(string.Join(" ", exception.Errors));
        }
        catch
        {
            _storage.Delete(savedPath);
            throw;
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveSupportingDocument, CrudAction.Update)]
    [RequestSizeLimit(LeaveDocumentStorage.MaxFileBytes + 1024 * 1024)]
    public async Task<IActionResult> Update(
        Guid id,
        LeaveSupportingDocumentRequest request,
        IFormFile? documentFile,
        CancellationToken cancellationToken)
    {
        var existing = await _documents.GetAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        var hasNewFile = documentFile is not null && documentFile.Length > 0;
        if (hasNewFile)
        {
            var fileError = _storage.Validate(documentFile);
            if (fileError is not null)
            {
                return ActionError(fileError);
            }
        }

        var previousPath = existing.DocumentPath;
        string? savedPath = null;
        if (hasNewFile && documentFile is not null)
        {
            savedPath = await _storage.SaveAsync(documentFile, cancellationToken);
            request.DocumentName = Path.GetFileName(documentFile.FileName);
            request.DocumentPath = savedPath;
            request.FileSizeBytes = documentFile.Length;
        }
        else
        {
            request.DocumentName = existing.DocumentName;
            request.DocumentPath = existing.DocumentPath;
            request.FileSizeBytes = existing.FileSizeBytes;
        }

        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            _storage.Delete(savedPath);
            return ValidationError();
        }

        try
        {
            await _documents.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            _storage.Delete(savedPath);
            return ActionError(string.Join(" ", exception.Errors));
        }
        catch
        {
            _storage.Delete(savedPath);
            throw;
        }

        if (savedPath is not null &&
            !string.IsNullOrWhiteSpace(previousPath) &&
            !string.Equals(previousPath, savedPath, StringComparison.OrdinalIgnoreCase))
        {
            _storage.Delete(previousPath);
        }

        return Json(new { success = true, message = "Supporting document updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveSupportingDocument, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var existing = await _documents.GetAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        try
        {
            await _documents.DeleteAsync(id, cancellationToken);
            _storage.Delete(existing.DocumentPath);
            return Json(new { success = true, message = "Supporting document deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveSupportingDocument, CrudAction.Read)]
    public async Task<IActionResult> DownloadDocument(Guid id, CancellationToken cancellationToken)
    {
        var document = await _documents.GetAsync(id, cancellationToken);
        var fullPath = _storage.GetPhysicalPath(document?.DocumentPath);
        if (document is null || fullPath is null)
        {
            return NotFound();
        }

        return PhysicalFile(fullPath, "application/octet-stream", document.DocumentName);
    }

    private IActionResult ActionError(string message) =>
        BadRequest(new
        {
            success = false,
            message,
            errors = new Dictionary<string, string[]> { ["Form"] = [message] }
        });

    private IActionResult ValidationError()
    {
        var errors = ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray());
        return BadRequest(new { success = false, message = "Please fix the highlighted fields.", errors });
    }

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmLeaveSupportingDocument, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmLeaveSupportingDocument, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmLeaveSupportingDocument, CrudAction.Delete);
    }
}
