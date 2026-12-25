using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

/// <summary>
/// Shared controller for metadata-driven HRM analytics reports. Each report has
/// a thin controller that supplies its page key and the matching read permission.
/// </summary>
[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public abstract class HrmReportControllerBase : BaseController
{
    private readonly IHrmAnalyticsReportService _reports;

    protected HrmReportControllerBase(IHrmAnalyticsReportService reports)
    {
        _reports = reports;
    }

    protected abstract string ReportKey { get; }

    [HttpGet]
    public IActionResult Index()
    {
        var definition = _reports.GetDefinition(ReportKey);
        ViewData["Title"] = definition.Title;
        ViewData["Subtitle"] = definition.Subtitle;
        return View("~/Areas/HRM/Views/Shared/HrmReport.cshtml", definition);
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken) =>
        Json(await _reports.GetPageAsync(ReportKey, filter, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Summary(
        [FromQuery] HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken) =>
        Json(await _reports.GetSummaryAsync(ReportKey, filter, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Lookups(
        string? employeeSearch,
        Guid? branchId,
        Guid? departmentId,
        CancellationToken cancellationToken) =>
        Json(await _reports.GetLookupsAsync(
            ReportKey,
            employeeSearch,
            branchId,
            departmentId,
            cancellationToken));
}
