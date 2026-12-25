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
public sealed class BonusReportController : PayrollControllerBase
{
    private readonly IFestivalBonusService _bonuses;

    public BonusReportController(IFestivalBonusService bonuses, IPermissionService permissions)
        : base(permissions)
    {
        _bonuses = bonuses;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmBonusReport, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmBonusReport, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? bonusYear,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _bonuses.GetAllAsync(bonusYear, branchId, employeeId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmBonusReport, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _bonuses.GetLookupsAsync(cancellationToken));
}
