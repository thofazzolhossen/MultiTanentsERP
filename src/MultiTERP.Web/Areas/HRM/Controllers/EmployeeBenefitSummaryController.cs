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
public sealed class EmployeeBenefitSummaryController : PayrollControllerBase
{
    private readonly IEmployeeBenefitSummaryService _summary;

    public EmployeeBenefitSummaryController(IEmployeeBenefitSummaryService summary, IPermissionService permissions)
        : base(permissions)
    {
        _summary = summary;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeBenefitSummary, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeBenefitSummary, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? branchId,
        string? benefitType,
        string? status,
        string? search,
        CancellationToken cancellationToken) =>
        Json(await _summary.GetAllAsync(branchId, benefitType, status, search, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeBenefitSummary, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _summary.GetLookupsAsync(cancellationToken));
}
