using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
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
public sealed class AttendanceMonitoringController : BaseController
{
    private static readonly string[] MonitoringPageKeys =
    [
        PageKeys.HrmAttendanceDashboard,
        PageKeys.HrmPresentEmployees,
        PageKeys.HrmAbsentEmployees,
        PageKeys.HrmLateEmployees,
        PageKeys.HrmEarlyOutEmployees,
        PageKeys.HrmMissingPunch,
        PageKeys.HrmOnLeaveEmployees,
        PageKeys.HrmOutOfOffice,
        PageKeys.HrmLiveAttendance,
        PageKeys.HrmEmployeeAttendanceHistory
    ];

    private readonly IAttendanceMonitoringService _monitoring;
    private readonly IPermissionService _permissions;

    public AttendanceMonitoringController(
        IAttendanceMonitoringService monitoring,
        IPermissionService permissions)
    {
        _monitoring = monitoring;
        _permissions = permissions;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceDashboard, CrudAction.Read)]
    public IActionResult Dashboard() => View("Dashboard");

    [HttpGet]
    [RequirePermission(PageKeys.HrmAttendanceDashboard, CrudAction.Read)]
    public async Task<IActionResult> DashboardData(DateTime? date, CancellationToken cancellationToken)
    {
        var data = await _monitoring.GetDashboardAsync(date, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Timing(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        if (!MonitoringPageKeys.Any(key => snapshot.Can(key, CrudAction.Read)))
        {
            return Forbid();
        }

        var data = await _monitoring.GetTimingAsync(date, employeeId, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPresentEmployees, CrudAction.Read)]
    public IActionResult PresentEmployees() => View("PresentEmployees");

    [HttpGet]
    [RequirePermission(PageKeys.HrmPresentEmployees, CrudAction.Read)]
    public async Task<IActionResult> PresentEmployeesList(
        DateTime? date, Guid? employeeId, CancellationToken cancellationToken) =>
        Json(await _monitoring.GetPresentAsync(date, employeeId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmAbsentEmployees, CrudAction.Read)]
    public IActionResult AbsentEmployees() => View("AbsentEmployees");

    [HttpGet]
    [RequirePermission(PageKeys.HrmAbsentEmployees, CrudAction.Read)]
    public async Task<IActionResult> AbsentEmployeesList(
        DateTime? date, Guid? employeeId, CancellationToken cancellationToken) =>
        Json(await _monitoring.GetAbsentAsync(date, employeeId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLateEmployees, CrudAction.Read)]
    public IActionResult LateEmployees() => View("LateEmployees");

    [HttpGet]
    [RequirePermission(PageKeys.HrmLateEmployees, CrudAction.Read)]
    public async Task<IActionResult> LateEmployeesList(
        DateTime? date, Guid? employeeId, CancellationToken cancellationToken) =>
        Json(await _monitoring.GetLateAsync(date, employeeId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmEarlyOutEmployees, CrudAction.Read)]
    public IActionResult EarlyOutEmployees() => View("EarlyOutEmployees");

    [HttpGet]
    [RequirePermission(PageKeys.HrmEarlyOutEmployees, CrudAction.Read)]
    public async Task<IActionResult> EarlyOutEmployeesList(
        DateTime? date, Guid? employeeId, CancellationToken cancellationToken) =>
        Json(await _monitoring.GetEarlyOutAsync(date, employeeId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmMissingPunch, CrudAction.Read)]
    public IActionResult MissingPunch() => View("MissingPunch");

    [HttpGet]
    [RequirePermission(PageKeys.HrmMissingPunch, CrudAction.Read)]
    public async Task<IActionResult> MissingPunchList(
        DateTime? date, Guid? employeeId, CancellationToken cancellationToken) =>
        Json(await _monitoring.GetMissingPunchAsync(date, employeeId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmOnLeaveEmployees, CrudAction.Read)]
    public IActionResult OnLeaveEmployees() => View("OnLeaveEmployees");

    [HttpGet]
    [RequirePermission(PageKeys.HrmOnLeaveEmployees, CrudAction.Read)]
    public async Task<IActionResult> OnLeaveEmployeesList(
        DateTime? date, Guid? employeeId, CancellationToken cancellationToken) =>
        Json(await _monitoring.GetOnLeaveAsync(date, employeeId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmOutOfOffice, CrudAction.Read)]
    public IActionResult OutOfOffice() => View("OutOfOffice");

    [HttpGet]
    [RequirePermission(PageKeys.HrmOutOfOffice, CrudAction.Read)]
    public async Task<IActionResult> OutOfOfficeList(
        DateTime? date, Guid? employeeId, CancellationToken cancellationToken) =>
        Json(await _monitoring.GetOutOfOfficeAsync(date, employeeId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLiveAttendance, CrudAction.Read)]
    public IActionResult Live() => View("Live");

    [HttpGet]
    [RequirePermission(PageKeys.HrmLiveAttendance, CrudAction.Read)]
    public async Task<IActionResult> LiveData(DateTime? date, CancellationToken cancellationToken)
    {
        var data = await _monitoring.GetLiveAsync(date, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeAttendanceHistory, CrudAction.Read)]
    public IActionResult History() => View("History");

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeAttendanceHistory, CrudAction.Read)]
    public async Task<IActionResult> HistoryData(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        string? status,
        CancellationToken cancellationToken)
    {
        var data = await _monitoring.GetHistoryAsync(
            employeeId, fromDate, toDate, status, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        if (!MonitoringPageKeys.Any(key => snapshot.Can(key, CrudAction.Read)))
        {
            return Forbid();
        }

        var lookups = await _monitoring.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }
}
