using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class AttendanceImportController : BaseController
{
    private const long MaxUploadBytes = 10 * 1024 * 1024;
    private static readonly string[] AllowedUploadExtensions = { ".xls", ".xlsx" };

    private readonly IAttendanceImportService _import;
    private readonly IPermissionService _permissions;

    public AttendanceImportController(
        IAttendanceImportService import,
        IPermissionService permissions)
    {
        _import = import;
        _permissions = permissions;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceImport, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmAttendanceImport, CrudAction.Create);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceImport, CrudAction.Read)]
    public async Task<IActionResult> History(CancellationToken cancellationToken)
    {
        var rows = await _import.GetHistoryAsync(cancellationToken);
        return Json(rows);
    }

    [HttpPost]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequirePermission(PageKeys.HrmAttendanceImport, CrudAction.Create)]
    public async Task<IActionResult> Upload(
        IFormFile? file,
        [FromForm] AttendanceImportRequest organizationScope,
        CancellationToken cancellationToken)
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
            var result = await _import.ImportAsync(stream, file.FileName, organizationScope, cancellationToken);

            return Json(new
            {
                success = result.Success,
                message = result.Message,
                totalRows = result.TotalRows,
                imported = result.Imported,
                updated = result.Updated,
                skipped = result.Skipped,
                failed = result.Failed,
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
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return BadRequest(new
            {
                success = false,
                message = "The file could not be read. Check that it is a valid Excel attendance file and try again."
            });
        }
    }
}
