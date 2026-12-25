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
public sealed class InsuranceReportController : PayrollControllerBase
{
    private readonly IInsuranceReportService _report;

    public InsuranceReportController(IInsuranceReportService report, IPermissionService permissions)
        : base(permissions)
    {
        _report = report;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmInsuranceReport, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmInsuranceReport, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? branchId,
        Guid? policyId,
        string? status,
        string? search,
        CancellationToken cancellationToken) =>
        Json(await _report.GetAllAsync(branchId, policyId, status, search, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmInsuranceReport, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _report.GetLookupsAsync(cancellationToken));
}
