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
public sealed class LeaveEmployeeBalanceController : BaseController
{
    private readonly ILeaveEmployeeBalanceService _balances;

    public LeaveEmployeeBalanceController(ILeaveEmployeeBalanceService balances)
    {
        _balances = balances;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveEmployeeBalance, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveEmployeeBalance, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? leaveYear,
        Guid? employeeId,
        Guid? departmentId,
        Guid? branchId,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _balances.GetAllAsync(
            leaveYear,
            employeeId,
            departmentId,
            branchId,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveEmployeeBalance, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _balances.GetLookupsAsync(cancellationToken));
}
