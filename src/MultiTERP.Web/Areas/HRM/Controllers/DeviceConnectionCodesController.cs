using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Exceptions;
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
public sealed class DeviceConnectionCodesController : BaseController
{
    private readonly IDeviceConnectionService _connections;
    private readonly IPermissionService _permissions;

    public DeviceConnectionCodesController(
        IDeviceConnectionService connections,
        IPermissionService permissions)
    {
        _connections = connections;
        _permissions = permissions;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmDeviceConnectionCodes, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmDeviceConnectionCodes, CrudAction.Update);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmDeviceConnectionCodes, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var rows = await _connections.GetAllAsync(cancellationToken);
        return Json(rows);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmDeviceConnectionCodes, CrudAction.Update)]
    public async Task<IActionResult> Generate(Guid deviceId, CancellationToken cancellationToken)
    {
        try
        {
            var issued = await _connections.GenerateCodeAsync(deviceId, cancellationToken);
            return Json(new { success = true, message = issued.Message, data = issued });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
        catch (NotFoundException exception)
        {
            return ActionError(exception.Message);
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmDeviceConnectionCodes, CrudAction.Update)]
    public async Task<IActionResult> Revoke(Guid deviceId, CancellationToken cancellationToken)
    {
        try
        {
            await _connections.RevokeCodeAsync(deviceId, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
        catch (NotFoundException exception)
        {
            return ActionError(exception.Message);
        }

        return Json(new { success = true, message = "Device connection code revoked." });
    }

    private IActionResult ActionError(string message) =>
        BadRequest(new
        {
            success = false,
            message,
            errors = new Dictionary<string, string[]> { ["Form"] = [message] }
        });
}
