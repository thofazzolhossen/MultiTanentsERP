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
public sealed class LeaveHistoryStatusController : BaseController
{
    private readonly ILeaveHistoryStatusService _history;

    public LeaveHistoryStatusController(ILeaveHistoryStatusService history)
    {
        _history = history;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveHistoryStatus, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveHistoryStatus, CrudAction.Read)]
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
        CancellationToken cancellationToken) =>
        Json(await _history.GetAllAsync(
            status,
            employeeId,
            leaveTypeId,
            fromDate,
            toDate,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveHistoryStatus, CrudAction.Read)]
    public async Task<IActionResult> Summary(
        Guid? employeeId,
        Guid? leaveTypeId,
        DateTime? fromDate,
        DateTime? toDate,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _history.GetSummaryAsync(
            employeeId,
            leaveTypeId,
            fromDate,
            toDate,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveHistoryStatus, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _history.GetLookupsAsync(cancellationToken));
}
