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
public sealed class ProvidentFundReportController : PayrollControllerBase
{
    private readonly IEmployeePfContributionService _contributions;

    public ProvidentFundReportController(IEmployeePfContributionService contributions, IPermissionService permissions)
        : base(permissions)
    {
        _contributions = contributions;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmProvidentFundReport, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmProvidentFundReport, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _contributions.GetAllAsync(payYear, payMonth, branchId, employeeId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmProvidentFundReport, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _contributions.GetLookupsAsync(cancellationToken));
}
