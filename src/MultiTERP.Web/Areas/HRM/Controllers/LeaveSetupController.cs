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
public sealed class LeaveSetupController : BaseController
{
    private readonly ILeaveSetupService _setup;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeaveTypeRequest> _typeValidator;
    private readonly IValidator<LeavePolicyRequest> _policyValidator;
    private readonly IValidator<LeaveEntitlementRequest> _entitlementValidator;

    public LeaveSetupController(
        ILeaveSetupService setup,
        IPermissionService permissions,
        IValidator<LeaveTypeRequest> typeValidator,
        IValidator<LeavePolicyRequest> policyValidator,
        IValidator<LeaveEntitlementRequest> entitlementValidator)
    {
        _setup = setup;
        _permissions = permissions;
        _typeValidator = typeValidator;
        _policyValidator = policyValidator;
        _entitlementValidator = entitlementValidator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Read)]
    public async Task<IActionResult> ListTypes(
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _setup.GetTypesAsync(branchIds, departmentIds, sectionIds, employeeIds, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Read)]
    public async Task<IActionResult> ListPolicies(
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _setup.GetPoliciesAsync(branchIds, departmentIds, sectionIds, employeeIds, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Read)]
    public async Task<IActionResult> ListCarryForwardRules(
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _setup.GetCarryForwardRulesAsync(branchIds, departmentIds, sectionIds, employeeIds, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Read)]
    public async Task<IActionResult> ListEncashmentRules(
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _setup.GetEncashmentRulesAsync(branchIds, departmentIds, sectionIds, employeeIds, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Read)]
    public async Task<IActionResult> ListEntitlements(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds,
        CancellationToken cancellationToken) =>
        Json(await _setup.GetEntitlementsAsync(
            leaveYear,
            employeeId,
            leaveTypeId,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _setup.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Create)]
    public async Task<IActionResult> CreateType(
        LeaveTypeRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_typeValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        LeaveTypeDto created;
        try
        {
            created = await _setup.CreateTypeAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave type created.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Update)]
    public async Task<IActionResult> UpdateType(
        Guid id,
        LeaveTypeRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_typeValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _setup.UpdateTypeAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave type updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Delete)]
    public async Task<IActionResult> DeleteType(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _setup.DeleteTypeAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave type deleted." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Create)]
    public async Task<IActionResult> CreatePolicy(
        LeavePolicyRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_policyValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        LeavePolicyDto created;
        try
        {
            created = await _setup.CreatePolicyAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave policy created.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Update)]
    public async Task<IActionResult> UpdatePolicy(
        Guid id,
        LeavePolicyRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_policyValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _setup.UpdatePolicyAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave policy updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Delete)]
    public async Task<IActionResult> DeletePolicy(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _setup.DeletePolicyAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave policy deleted." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Create)]
    public async Task<IActionResult> CreateEntitlement(
        LeaveEntitlementRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_entitlementValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        LeaveEntitlementDto created;
        try
        {
            created = await _setup.CreateEntitlementAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave entitlement saved.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Update)]
    public async Task<IActionResult> UpdateEntitlement(
        Guid id,
        LeaveEntitlementRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_entitlementValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _setup.UpdateEntitlementAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave entitlement updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLeaveType, CrudAction.Delete)]
    public async Task<IActionResult> DeleteEntitlement(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _setup.DeleteEntitlementAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Leave entitlement deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmLeaveType, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmLeaveType, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmLeaveType, CrudAction.Delete);
    }
}
