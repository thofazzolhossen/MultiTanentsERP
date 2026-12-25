using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Reporting;
using MultiTERP.Shared.Constants;
using MultiTERP.Shared.Enums;
using MultiTERP.Web.Extensions;

namespace MultiTERP.Web.Controllers;

/// <summary>
/// Single global entry point for the top-bar report download menu. Every module
/// registers an IReportProvider and every format is rendered by the shared free
/// report renderers (PDF, Excel, Word, CSV).
/// </summary>
[Authorize]
public sealed class ReportsController : BaseController
{
    private readonly IReportProviderRegistry _providers;
    private readonly IReportExportService _exporter;
    private readonly IPermissionService _permissions;
    private readonly ICurrentUserService _currentUser;

    public ReportsController(
        IReportProviderRegistry providers,
        IReportExportService exporter,
        IPermissionService permissions,
        ICurrentUserService currentUser)
    {
        _providers = providers;
        _exporter = exporter;
        _permissions = permissions;
        _currentUser = currentUser;
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Download(
        string? report,
        string? format,
        CancellationToken cancellationToken)
    {
        var provider = _providers.Find(report);
        if (provider is null)
        {
            return NotFound(new { success = false, message = "Report was not found." });
        }

        var userId = _currentUser.UserId ?? User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var access = await _permissions.GetSnapshotAsync(userId.Value, cancellationToken);
        if (!access.IsModuleEnabled(provider.ModuleKey) ||
            !access.Can(provider.PageKey, CrudAction.Read))
        {
            return Forbid();
        }

        var formatKey = string.IsNullOrWhiteSpace(format) ? "pdf" : format.Trim().ToLowerInvariant();
        if (!_exporter.SupportedFormats.Contains(formatKey, StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                success = false,
                message = $"Report format '{formatKey}' is not supported. Use pdf, xlsx, docx or csv."
            });
        }

        var query = ReportQuery.From(Request.Query.ToDictionary(
            pair => pair.Key,
            pair => (string?)pair.Value.ToString(),
            StringComparer.OrdinalIgnoreCase));

        var tenantName = User.FindFirst(AppClaimTypes.TenantName)?.Value;
        var context = new ReportBuildContext(
            _currentUser.TenantId,
            tenantName,
            _currentUser.DisplayName ?? _currentUser.UserName,
            DateTime.UtcNow);

        try
        {
            var result = await _exporter.ExportAsync(
                provider.Key,
                formatKey,
                query,
                context,
                cancellationToken);
            return File(result.Content, result.ContentType, result.FileName);
        }
        catch (ValidationAppException exception)
        {
            return BadRequest(new { success = false, message = exception.Message });
        }
        catch (NotFoundException exception)
        {
            return NotFound(new { success = false, message = exception.Message });
        }
    }
}
