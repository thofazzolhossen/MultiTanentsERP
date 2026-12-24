using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Exceptions;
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
public sealed class PunchMachineAttendanceController : BaseController
{
    private readonly IPunchMachineAttendanceService _attendance;
    private readonly IPermissionService _permissions;

    public PunchMachineAttendanceController(
        IPunchMachineAttendanceService attendance,
        IPermissionService permissions)
    {
        _attendance = attendance;
        _permissions = permissions;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPunchMachineAttendance, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanProcess = snapshot.Can(PageKeys.HrmPunchMachineAttendance, CrudAction.Create);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPunchMachineAttendance, CrudAction.Read)]
    public async Task<IActionResult> Preview(
        DateTime? fromDate,
        DateTime? toDate,
        Guid? employeeId,
        Guid? deviceId,
        CancellationToken cancellationToken)
    {
        var rows = await _attendance.GetCandidatesAsync(
            fromDate, toDate, employeeId, deviceId, cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPunchMachineAttendance, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _attendance.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmPunchMachineAttendance, CrudAction.Create)]
    public async Task<IActionResult> Process(
        PunchMachineAttendanceRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _attendance.ProcessAsync(request, cancellationToken);
            return Json(new { success = true, message = result.Message, data = result });
        }
        catch (ValidationAppException exception)
        {
            var message = string.Join(" ", exception.Errors);
            return BadRequest(new
            {
                success = false,
                message,
                errors = new Dictionary<string, string[]> { ["Form"] = [message] }
            });
        }
    }
}
