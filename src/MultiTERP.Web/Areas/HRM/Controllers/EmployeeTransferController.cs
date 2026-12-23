using FluentValidation;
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
public sealed class EmployeeTransferController : BaseController
{
    private readonly IEmployeeTransferService _transfers;
    private readonly IPermissionService _permissions;
    private readonly IValidator<EmployeeTransferRequest> _validator;

    public EmployeeTransferController(
        IEmployeeTransferService transfers,
        IPermissionService permissions,
        IValidator<EmployeeTransferRequest> validator)
    {
        _transfers = transfers;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeTransfer, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeTransfer, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var rows = await _transfers.GetAllAsync(cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeTransfer, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _transfers.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeTransfer, CrudAction.Create)]
    public async Task<IActionResult> Create(
        EmployeeTransferRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        EmployeeTransferDto created;
        try
        {
            created = await _transfers.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Employee transfer recorded.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeTransfer, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        EmployeeTransferRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _transfers.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Employee transfer updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeTransfer, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _transfers.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Employee transfer deleted." });
    }

    private IActionResult ActionError(string message) =>
        BadRequest(new
        {
            success = false,
            message,
            errors = new Dictionary<string, string[]> { ["Form"] = [message] }
        });

    private IActionResult ValidationError()
    {
        var errors = ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray());

        return BadRequest(new
        {
            success = false,
            message = "Please fix the highlighted fields.",
            errors
        });
    }

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmEmployeeTransfer, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmEmployeeTransfer, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmEmployeeTransfer, CrudAction.Delete);
    }
}
