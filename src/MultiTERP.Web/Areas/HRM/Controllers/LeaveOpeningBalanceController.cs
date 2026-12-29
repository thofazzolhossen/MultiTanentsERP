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
public sealed class LeaveOpeningBalanceController : BaseController
{
    private readonly ILeaveOpeningBalanceService _balances;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeaveOpeningBalanceRequest> _validator;

    public LeaveOpeningBalanceController(
        ILeaveOpeningBalanceService balances,
        IPermissionService permissions,
        IValidator<LeaveOpeningBalanceRequest> validator)
    {
        _balances = balances;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveOpeningBalance, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveOpeningBalance, CrudAction.Read)]
    public async Task<IActionResult> Matrix(
        int? leaveYear,
        Guid? leaveTypeId,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken)
    {
        var matrix = await _balances.GetMatrixAsync(
            leaveYear,
            leaveTypeId,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);
        return Json(matrix);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveOpeningBalance, CrudAction.Update)]
    public async Task<IActionResult> SaveMatrix(
        [FromBody] LeaveOpeningBalanceMatrixSaveRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _balances.SaveMatrixAsync(request, cancellationToken);
            return Json(new
            {
                success = true,
                message = result.SavedCount == 0
                    ? $"No opening balance changes to save for leave year {request.LeaveYear}."
                    : $"Saved {result.SavedCount} opening balance change(s) for leave year {request.LeaveYear}.",
                data = result
            });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveOpeningBalance, CrudAction.Update)]
    public async Task<IActionResult> CopyToNextYear(
        [FromBody] LeaveOpeningBalanceCopyRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _balances.CopyToNextYearAsync(request, cancellationToken);
            string message;
            if (result.SourceCount == 0)
            {
                message = $"No opening balances found in {result.SourceYear} to copy.";
            }
            else if (result.CopiedCount == 0)
            {
                message = $"Leave year {result.TargetYear} already matches {result.SourceYear} " +
                          $"({result.SkippedCount} opening balance(s) unchanged).";
            }
            else
            {
                message = $"Copied {result.CopiedCount} opening balance(s) from {result.SourceYear} to {result.TargetYear} " +
                          $"({result.CreatedCount} created, {result.UpdatedCount} updated" +
                          (result.SkippedCount > 0 ? $", {result.SkippedCount} unchanged" : string.Empty) + ").";
            }

            return Json(new
            {
                success = true,
                message,
                data = result
            });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveOpeningBalance, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken)
    {
        var rows = await _balances.GetAllAsync(
            leaveYear,
            employeeId,
            leaveTypeId,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveOpeningBalance, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _balances.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveOpeningBalance, CrudAction.Create)]
    public async Task<IActionResult> Create(
        LeaveOpeningBalanceRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        LeaveOpeningBalanceDto created;
        try
        {
            created = await _balances.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Opening balance saved.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveOpeningBalance, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        LeaveOpeningBalanceRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _balances.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Opening balance updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveOpeningBalance, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _balances.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Opening balance deleted." });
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

        return BadRequest(new { success = false, message = "Please fix the highlighted fields.", errors });
    }

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmLeaveOpeningBalance, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmLeaveOpeningBalance, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmLeaveOpeningBalance, CrudAction.Delete);
    }
}
