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
public sealed class SalarySheetController : PayrollControllerBase
{
    private readonly ISalarySheetService _salarySheet;

    public SalarySheetController(ISalarySheetService salarySheet, IPermissionService permissions)
        : base(permissions)
    {
        _salarySheet = salarySheet;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmSalarySheet, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmSalarySheet, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        Guid? runId,
        string? status,
        CancellationToken cancellationToken) =>
        Json(await _salarySheet.GetAllAsync(
            payYear, payMonth, branchId, employeeId, runId, status, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmSalarySheet, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _salarySheet.GetLookupsAsync(cancellationToken));
}
