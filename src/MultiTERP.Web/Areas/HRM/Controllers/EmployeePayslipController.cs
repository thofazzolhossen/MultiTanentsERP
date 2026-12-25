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
public sealed class EmployeePayslipController : PayrollControllerBase
{
    private readonly IEmployeePayslipService _payslips;

    public EmployeePayslipController(IEmployeePayslipService payslips, IPermissionService permissions)
        : base(permissions)
    {
        _payslips = payslips;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeePayslip, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeePayslip, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        Guid? runId,
        CancellationToken cancellationToken) =>
        Json(await _payslips.GetAllAsync(
            payYear, payMonth, branchId, employeeId, runId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeePayslip, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _payslips.GetLookupsAsync(cancellationToken));
}
