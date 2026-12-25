using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class WelfareExpenseReportController : PayrollControllerBase
{
    private readonly IWelfareExpenseReportService _report;

    public WelfareExpenseReportController(IWelfareExpenseReportService report, IPermissionService permissions)
        : base(permissions)
    {
        _report = report;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmWelfareExpenseReport, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmWelfareExpenseReport, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? year,
        Guid? branchId,
        Guid? employeeId,
        Guid? fundId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _report.GetAllAsync(year, branchId, employeeId, fundId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmWelfareExpenseReport, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _report.GetLookupsAsync(cancellationToken));
}
