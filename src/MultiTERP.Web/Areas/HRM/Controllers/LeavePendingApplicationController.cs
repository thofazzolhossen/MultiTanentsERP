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
using MultiTERP.Web.Services;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class LeavePendingApplicationController : BaseController
{
    private readonly ILeavePendingApplicationService _pending;
    private readonly IPermissionService _permissions;
    private readonly ILeaveDocumentStorage _documents;

    public LeavePendingApplicationController(
        ILeavePendingApplicationService pending,
        IPermissionService permissions,
        ILeaveDocumentStorage documents)
    {
        _pending = pending;
        _permissions = permissions;
        _documents = documents;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeavePendingApplication, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeavePendingApplication, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _pending.GetAllAsync(
            employeeId,
            leaveTypeId,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeavePendingApplication, CrudAction.Read)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var application = await _pending.GetAsync(id, cancellationToken);
        return application is null ? NotFound() : Json(application);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeavePendingApplication, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _pending.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeavePendingApplication, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var application = await _pending.GetAsync(id, cancellationToken);
            await _pending.DeleteAsync(id, cancellationToken);
            _documents.Delete(application?.SupportingDocumentPath);
            return Json(new { success = true, message = "Pending leave application withdrawn." });
        }
        catch (ValidationAppException exception)
        {
            return BadRequest(new
            {
                success = false,
                message = string.Join(" ", exception.Errors),
                errors = new Dictionary<string, string[]> { ["Form"] = [string.Join(" ", exception.Errors)] }
            });
        }
    }

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmLeavePendingApplication, CrudAction.Delete);
    }
}
