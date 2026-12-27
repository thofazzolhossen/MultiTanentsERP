using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class DailyAttendanceController : BaseController
{
    private readonly IDailyAttendanceService _attendance;

    public DailyAttendanceController(IDailyAttendanceService attendance)
    {
        _attendance = attendance;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmDailyAttendance, CrudAction.Read)]
    public IActionResult Index()
    {
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmDailyAttendance, CrudAction.Read)]
    public async Task<IActionResult> List(
        DateTime? fromDate,
        DateTime? toDate,
        Guid? employeeId,
        string? status,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken)
    {
        var rows = await _attendance.GetAllAsync(
            fromDate, toDate, employeeId, status,
            branchIds, departmentIds, sectionIds, employeeIds,
            cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmDailyAttendance, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _attendance.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }
}
