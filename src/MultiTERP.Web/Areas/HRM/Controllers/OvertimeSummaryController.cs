using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class OvertimeSummaryController : BaseController
{
    private readonly IOvertimeSummaryService _summary;

    public OvertimeSummaryController(IOvertimeSummaryService summary)
    {
        _summary = summary;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeSummary, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeSummary, CrudAction.Read)]
    public async Task<IActionResult> List(
        DateTime? fromDate,
        DateTime? toDate,
        Guid? employeeId,
        CancellationToken cancellationToken)
    {
        var rows = await _summary.GetSummaryAsync(fromDate, toDate, employeeId, cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeSummary, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _summary.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }
}
