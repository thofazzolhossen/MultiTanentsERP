using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class DeviceSyncStatusController : BaseController
{
    private readonly IDeviceSyncStatusService _status;
    private readonly IPermissionService _permissions;

    public DeviceSyncStatusController(
        IDeviceSyncStatusService status,
        IPermissionService permissions)
    {
        _status = status;
        _permissions = permissions;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmDeviceSyncStatus, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanReadConnectionCodes = snapshot.Can(PageKeys.HrmDeviceConnectionCodes, CrudAction.Read);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmDeviceSyncStatus, CrudAction.Read)]
    public async Task<IActionResult> Overview(CancellationToken cancellationToken)
    {
        var overview = await _status.GetOverviewAsync(cancellationToken);
        return Json(overview);
    }
}
