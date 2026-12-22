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
public sealed class EmployeeInformationController : BaseController
{
    private const long MaxFileBytes = 20 * 1024 * 1024;
    private const string PhotoFolder = "employee";

    private static readonly string[] AllowedFileExtensions =
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
        ".txt", ".csv", ".rtf", ".png", ".jpg", ".jpeg", ".gif", ".webp", ".zip"
    };

    private readonly IEmployeeInformationService _employees;
    private readonly IPermissionService _permissions;
    private readonly IValidator<EmployeeInformationRequest> _validator;
    private readonly IImageStorageService _images;

    public EmployeeInformationController(
        IEmployeeInformationService employees,
        IPermissionService permissions,
        IValidator<EmployeeInformationRequest> validator,
        IImageStorageService images)
    {
        _employees = employees;
        _permissions = permissions;
        _validator = validator;
        _images = images;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeInformation, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetInfoActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet("/HRM/EmployeeEntry")]
    [RequirePermission(PageKeys.HrmEmployeeEntry, CrudAction.Read)]
    public async Task<IActionResult> Entry(CancellationToken cancellationToken)
    {
        await SetEntryActionFlagsAsync(cancellationToken);
        ViewBag.Lookups = await _employees.GetLookupsAsync(cancellationToken: cancellationToken);
        return View("Entry");
    }

    [HttpGet]
    [RequireAnyPermission(
        PageKeys.HrmEmployeeInformation, CrudAction.Read,
        PageKeys.HrmEmployeeEntry, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var employees = await _employees.GetAllAsync(cancellationToken);
        return Json(employees);
    }

    [HttpGet]
    [RequireAnyPermission(
        PageKeys.HrmEmployeeInformation, CrudAction.Read,
        PageKeys.HrmEmployeeEntry, CrudAction.Read)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var employee = await _employees.GetAsync(id, cancellationToken);
        if (employee is null)
        {
            return NotFound();
        }

        return Json(new { success = true, data = employee });
    }

    [HttpGet]
    [RequireAnyPermission(
        PageKeys.HrmEmployeeInformation, CrudAction.Read,
        PageKeys.HrmEmployeeEntry, CrudAction.Read)]
    public async Task<IActionResult> Lookups(
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var lookups = await _employees.GetLookupsAsync(excludeId, cancellationToken);

        // Managers excluding the employee being edited are exposed separately.
        return Json(lookups);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeEntry, CrudAction.Create)]
    public async Task<IActionResult> Create(
        EmployeeInformationRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        EmployeeInformationDetailDto created;
        try
        {
            created = await _employees.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new
        {
            success = true,
            message = "Employee created.",
            data = new
            {
                id = created.Id,
                employeeNo = created.EmployeeNo,
                fullName = $"{created.FirstName} {created.LastName}".Trim()
            }
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeEntry, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        EmployeeInformationRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _employees.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Employee updated.", data = new { id } });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeEntry, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var existing = await _employees.GetAsync(id, cancellationToken);
            await _employees.DeleteAsync(id, cancellationToken);
            _images.Delete(existing?.PhotoPath, PhotoFolder);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Employee deleted." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeEntry, CrudAction.Update)]
    public async Task<IActionResult> UploadPhoto(
        Guid employeeId,
        IFormFile? photo,
        CancellationToken cancellationToken)
    {
        if (photo is null)
        {
            return ActionError("Choose an image to upload.");
        }

        var imageError = _images.Validate(photo);
        if (imageError is not null)
        {
            return ActionError(imageError);
        }

        string? savedPath = null;
        try
        {
            savedPath = await _images.SaveAsync(photo, PhotoFolder, cancellationToken);
            var previousPath = await _employees.SetPhotoAsync(employeeId, savedPath, cancellationToken);
            if (!string.IsNullOrWhiteSpace(previousPath) &&
                !string.Equals(previousPath, savedPath, StringComparison.OrdinalIgnoreCase))
            {
                _images.Delete(previousPath, PhotoFolder);
            }

            return Json(new
            {
                success = true,
                message = "Employee photo updated.",
                data = new { photoPath = savedPath }
            });
        }
        catch (ValidationAppException exception)
        {
            _images.Delete(savedPath, PhotoFolder);
            return ActionError(string.Join(" ", exception.Errors));
        }
        catch
        {
            _images.Delete(savedPath, PhotoFolder);
            throw;
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeEntry, CrudAction.Update)]
    public async Task<IActionResult> DeletePhoto(Guid employeeId, CancellationToken cancellationToken)
    {
        try
        {
            var previousPath = await _employees.SetPhotoAsync(employeeId, null, cancellationToken);
            _images.Delete(previousPath, PhotoFolder);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Employee photo removed." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeEntry, CrudAction.Update)]
    [RequestSizeLimit(MaxFileBytes + 1024 * 1024)]
    public async Task<IActionResult> UploadFile(
        Guid employeeId,
        string? title,
        string? documentType,
        string? remarks,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return ActionError("Choose a document to upload.");
        }

        if (file.Length > MaxFileBytes)
        {
            return ActionError("The file is too large. Upload a file 20 MB or smaller.");
        }

        var fileName = Path.GetFileName(file.FileName);
        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(fileName) ||
            string.IsNullOrWhiteSpace(extension) ||
            !AllowedFileExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return ActionError("Upload a PDF, Office document, text/CSV, image or ZIP file.");
        }

        try
        {
            await using var memory = new MemoryStream();
            await file.CopyToAsync(memory, cancellationToken);
            var content = memory.ToArray();

            var created = await _employees.AddFileAsync(
                employeeId,
                new EmployeeFileUploadData(
                    string.IsNullOrWhiteSpace(title) ? fileName : title.Trim(),
                    documentType?.Trim(),
                    fileName,
                    string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                    content.LongLength,
                    remarks?.Trim(),
                    content),
                cancellationToken);

            return Json(new { success = true, message = "File uploaded.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpGet]
    [RequireAnyPermission(
        PageKeys.HrmEmployeeInformation, CrudAction.Read,
        PageKeys.HrmEmployeeEntry, CrudAction.Read)]
    public async Task<IActionResult> DownloadFile(Guid id, CancellationToken cancellationToken)
    {
        var file = await _employees.GetFileAsync(id, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeEntry, CrudAction.Delete)]
    public async Task<IActionResult> DeleteFile(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _employees.DeleteFileAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "File deleted." });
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

        return BadRequest(new
        {
            success = false,
            message = "Please fix the highlighted fields.",
            errors
        });
    }

    private async Task SetEntryActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmEmployeeEntry, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmEmployeeEntry, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmEmployeeEntry, CrudAction.Delete);
    }

    private async Task SetInfoActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanOpenEntry = snapshot.Can(PageKeys.HrmEmployeeEntry, CrudAction.Read);
    }
}
