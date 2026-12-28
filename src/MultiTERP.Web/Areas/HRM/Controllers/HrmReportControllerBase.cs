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
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid? branchId,
        Guid? departmentId,
        Guid? sectionId,
        CancellationToken cancellationToken) =>
        Json(await _reports.GetLookupsAsync(
            ReportKey,
            employeeSearch,
            Combine(branchId, branchIds),
            Combine(departmentId, departmentIds),
            Combine(sectionId, sectionIds),
            cancellationToken));

    private static Guid[] Combine(Guid? single, Guid[]? many)
    {
        var ids = (many ?? [])
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();
        if (single.HasValue && single.Value != Guid.Empty && !ids.Contains(single.Value))
        {
            ids.Add(single.Value);
        }

        return ids.ToArray();
    }
}
