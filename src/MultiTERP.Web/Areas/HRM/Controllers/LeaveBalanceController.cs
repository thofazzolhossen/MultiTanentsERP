using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class LeaveBalanceController : BaseController
{
    private readonly ILeaveBalanceService _balances;

    public LeaveBalanceController(ILeaveBalanceService balances)
    {
        _balances = balances;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveBalance, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveBalance, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid? departmentId,
        Guid? branchId,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken)
    {
        var rows = await _balances.GetBalancesAsync(
            leaveYear,
            employeeId,
            leaveTypeId,
            departmentId,
            branchId,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveBalance, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _balances.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }
}
