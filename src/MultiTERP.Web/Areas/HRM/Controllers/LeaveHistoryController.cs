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
public sealed class LeaveHistoryController : BaseController
{
    private readonly ILeaveHistoryService _history;

    public LeaveHistoryController(ILeaveHistoryService history)
    {
        _history = history;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveHistory, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveHistory, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        DateTime? fromDate,
        DateTime? toDate,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken)
    {
        var rows = await _history.GetAllAsync(
            status,
            employeeId,
            leaveTypeId,
            fromDate,
            toDate,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveHistory, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _history.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }
}
