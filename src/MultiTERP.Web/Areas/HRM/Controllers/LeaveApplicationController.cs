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
public sealed class LeaveApplicationController : BaseController
{
    private readonly ILeaveApplicationService _applications;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeaveApplicationRequest> _validator;
    private readonly ILeaveDocumentStorage _documents;

    public LeaveApplicationController(
        ILeaveApplicationService applications,
        IPermissionService permissions,
        IValidator<LeaveApplicationRequest> validator,
        ILeaveDocumentStorage documents)
    {
        _applications = applications;
        _permissions = permissions;
        _validator = validator;
        _documents = documents;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveApplication, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveApplication, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        DateTime? fromDate,
        DateTime? toDate,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken)
    {
        var rows = await _applications.GetAllAsync(
            status,
            employeeId,
            leaveTypeId,
            fromDate,
            toDate,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveApplication, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _applications.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveApplication, CrudAction.Read)]
    public async Task<IActionResult> BalancePreview(
        Guid employeeId,
        Guid leaveTypeId,
        DateTime? fromDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var preview = await _applications.GetBalancePreviewAsync(
                employeeId,
                leaveTypeId,
                fromDate,
                cancellationToken);
            return Json(preview);
        }
        catch (ValidationAppException exception)
        {
            return BadRequest(new
            {
                success = false,
                message = string.Join(" ", exception.Errors)
            });
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveApplication, CrudAction.Create)]
    [RequestSizeLimit(LeaveDocumentStorage.MaxFileBytes + 1024 * 1024)]
    public async Task<IActionResult> Create(
        LeaveApplicationRequest request,
        IFormFile? supportingDocument,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var documentError = _documents.Validate(supportingDocument);
        if (documentError is not null)
        {
            return ActionError(documentError);
        }

        string? savedPath = null;
        if (supportingDocument is not null && supportingDocument.Length > 0)
        {
            savedPath = await _documents.SaveAsync(supportingDocument, cancellationToken);
            request.SupportingDocumentName = Path.GetFileName(supportingDocument.FileName);
            request.SupportingDocumentPath = savedPath;
        }

        LeaveApplicationDto created;
        try
        {
            created = await _applications.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            _documents.Delete(savedPath);
            return ActionError(string.Join(" ", exception.Errors));
        }
        catch
        {
            _documents.Delete(savedPath);
            throw;
        }

        return Json(new { success = true, message = "Leave application submitted.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveApplication, CrudAction.Update)]
    [RequestSizeLimit(LeaveDocumentStorage.MaxFileBytes + 1024 * 1024)]
    public async Task<IActionResult> Update(
        Guid id,
        LeaveApplicationRequest request,
        IFormFile? supportingDocument,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var documentError = _documents.Validate(supportingDocument);
        if (documentError is not null)
        {
            return ActionError(documentError);
        }

        var previousPath = supportingDocument is not null && supportingDocument.Length > 0
            ? (await _applications.GetAsync(id, cancellationToken))?.SupportingDocumentPath
            : null;

        string? savedPath = null;
        if (supportingDocument is not null && supportingDocument.Length > 0)
        {
            savedPath = await _documents.SaveAsync(supportingDocument, cancellationToken);
            request.SupportingDocumentName = Path.GetFileName(supportingDocument.FileName);
            request.SupportingDocumentPath = savedPath;
        }

        try
        {
            await _applications.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            _documents.Delete(savedPath);
            return ActionError(string.Join(" ", exception.Errors));
        }
        catch
        {
            _documents.Delete(savedPath);
            throw;
        }

        if (savedPath is not null &&
            !string.IsNullOrWhiteSpace(previousPath) &&
            !string.Equals(previousPath, savedPath, StringComparison.OrdinalIgnoreCase))
        {
            _documents.Delete(previousPath);
        }

        return Json(new { success = true, message = "Leave application updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveApplication, CrudAction.Update)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _applications.CancelAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave application cancelled." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveApplication, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var application = await _applications.GetAsync(id, cancellationToken);
            await _applications.DeleteAsync(id, cancellationToken);
            _documents.Delete(application?.SupportingDocumentPath);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave application deleted." });
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveApplication, CrudAction.Read)]
    public async Task<IActionResult> DownloadDocument(Guid id, CancellationToken cancellationToken)
    {
        var application = await _applications.GetAsync(id, cancellationToken);
        var fullPath = _documents.GetPhysicalPath(application?.SupportingDocumentPath);
        if (application is null || fullPath is null)
        {
            return NotFound();
        }

        var fileName = string.IsNullOrWhiteSpace(application.SupportingDocumentName)
            ? Path.GetFileName(fullPath)
            : application.SupportingDocumentName;
        return PhysicalFile(fullPath, "application/octet-stream", fileName);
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmLeaveApplication, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmLeaveApplication, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmLeaveApplication, CrudAction.Delete);
    }
}
