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
public sealed class MedicalClaimReportController : PayrollControllerBase
{
    private readonly IMedicalClaimReportService _report;

    public MedicalClaimReportController(IMedicalClaimReportService report, IPermissionService permissions)
        : base(permissions)
    {
        _report = report;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmMedicalClaimReport, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmMedicalClaimReport, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? claimYear,
        Guid? branchId,
        Guid? employeeId,
        Guid? benefitId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _report.GetAllAsync(claimYear, branchId, employeeId, benefitId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmMedicalClaimReport, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _report.GetLookupsAsync(cancellationToken));
}
