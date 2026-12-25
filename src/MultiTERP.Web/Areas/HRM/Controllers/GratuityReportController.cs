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
public sealed class GratuityReportController : PayrollControllerBase
{
    private readonly IGratuitySettlementService _settlements;

    public GratuityReportController(IGratuitySettlementService settlements, IPermissionService permissions)
        : base(permissions)
    {
        _settlements = settlements;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmGratuityReport, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmGratuityReport, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken) =>
        Json(await _settlements.GetAllAsync(status, branchId, employeeId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmGratuityReport, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _settlements.GetLookupsAsync(cancellationToken));
}
