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
public sealed class PayrollSummaryController : PayrollControllerBase
{
    private readonly IPayrollSummaryService _summary;

    public PayrollSummaryController(IPayrollSummaryService summary, IPermissionService permissions)
        : base(permissions)
    {
        _summary = summary;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollSummary, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollSummary, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _summary.GetAllAsync(payYear, payMonth, branchId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollSummary, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _summary.GetLookupsAsync(cancellationToken));
}
