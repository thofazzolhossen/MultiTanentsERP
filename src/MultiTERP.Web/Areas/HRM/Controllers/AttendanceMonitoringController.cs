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
    public async Task<IActionResult> DashboardData(
        [FromQuery] AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken)
    {
        var data = await _monitoring.GetDashboardAsync(filter, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPresentEmployees, CrudAction.Read)]
    public IActionResult PresentEmployees() => View("PresentEmployees");

    [HttpGet]
    [RequirePermission(PageKeys.HrmPresentEmployees, CrudAction.Read)]
    public async Task<IActionResult> PresentEmployeesList(
        [FromQuery] AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken) =>
        Json(await _monitoring.GetPresentAsync(filter, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmAbsentEmployees, CrudAction.Read)]
    public IActionResult AbsentEmployees() => View("AbsentEmployees");

    [HttpGet]
    [RequirePermission(PageKeys.HrmAbsentEmployees, CrudAction.Read)]
    public async Task<IActionResult> AbsentEmployeesList(
        [FromQuery] AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken) =>
        Json(await _monitoring.GetAbsentAsync(filter, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLateEmployees, CrudAction.Read)]
    public IActionResult LateEmployees() => View("LateEmployees");

    [HttpGet]
    [RequirePermission(PageKeys.HrmLateEmployees, CrudAction.Read)]
    public async Task<IActionResult> LateEmployeesList(
        [FromQuery] AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken) =>
        Json(await _monitoring.GetLateAsync(filter, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmEarlyOutEmployees, CrudAction.Read)]
    public IActionResult EarlyOutEmployees() => View("EarlyOutEmployees");

    [HttpGet]
    [RequirePermission(PageKeys.HrmEarlyOutEmployees, CrudAction.Read)]
    public async Task<IActionResult> EarlyOutEmployeesList(
        [FromQuery] AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken) =>
        Json(await _monitoring.GetEarlyOutAsync(filter, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmMissingPunch, CrudAction.Read)]
    public IActionResult MissingPunch() => View("MissingPunch");

    [HttpGet]
    [RequirePermission(PageKeys.HrmMissingPunch, CrudAction.Read)]
    public async Task<IActionResult> MissingPunchList(
        [FromQuery] AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken) =>
        Json(await _monitoring.GetMissingPunchAsync(filter, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmOnLeaveEmployees, CrudAction.Read)]
    public IActionResult OnLeaveEmployees() => View("OnLeaveEmployees");

    [HttpGet]
    [RequirePermission(PageKeys.HrmOnLeaveEmployees, CrudAction.Read)]
    public async Task<IActionResult> OnLeaveEmployeesList(
        [FromQuery] AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken) =>
        Json(await _monitoring.GetOnLeaveAsync(filter, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmOutOfOffice, CrudAction.Read)]
    public IActionResult OutOfOffice() => View("OutOfOffice");

    [HttpGet]
    [RequirePermission(PageKeys.HrmOutOfOffice, CrudAction.Read)]
    public async Task<IActionResult> OutOfOfficeList(
        [FromQuery] AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken) =>
        Json(await _monitoring.GetOutOfOfficeAsync(filter, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLiveAttendance, CrudAction.Read)]
    public IActionResult Live() => View("Live");

    [HttpGet]
    [RequirePermission(PageKeys.HrmLiveAttendance, CrudAction.Read)]
    public async Task<IActionResult> LiveData(
        [FromQuery] AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken)
    {
        var data = await _monitoring.GetLiveAsync(filter, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeAttendanceHistory, CrudAction.Read)]
    public IActionResult History() => View("History");

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeAttendanceHistory, CrudAction.Read)]
    public async Task<IActionResult> HistoryData(
        [FromQuery] AttendanceMonitoringFilterRequest filter,
        string? status,
        CancellationToken cancellationToken)
    {
        var data = await _monitoring.GetHistoryAsync(filter, status, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> DefaultDate(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        if (!MonitoringPageKeys.Any(key => snapshot.Can(key, CrudAction.Read)))
        {
            return Forbid();
        }

        var date = await _monitoring.GetDefaultDateAsync(cancellationToken);
        return Json(new { date = date.ToString("yyyy-MM-dd") });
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
