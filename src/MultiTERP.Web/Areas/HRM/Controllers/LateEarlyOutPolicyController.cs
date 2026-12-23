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
public sealed class LateEarlyOutPolicyController : BaseController
{
    private readonly ILateEarlyOutPolicyService _policies;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LateEarlyOutPolicyRequest> _validator;

    public LateEarlyOutPolicyController(
        ILateEarlyOutPolicyService policies,
        IPermissionService permissions,
        IValidator<LateEarlyOutPolicyRequest> validator)
    {
        _policies = policies;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLateEarlyOutPolicy, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmLateEarlyOutPolicy, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var rows = await _policies.GetAllAsync(cancellationToken);
        return Json(rows);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLateEarlyOutPolicy, CrudAction.Create)]
    public async Task<IActionResult> Create(LateEarlyOutPolicyRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        LateEarlyOutPolicyDto created;
        try
        {
            created = await _policies.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Late & early out policy created.", data = created });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLateEarlyOutPolicy, CrudAction.Update)]
    public async Task<IActionResult> Update(Guid id, LateEarlyOutPolicyRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _policies.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Late & early out policy updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmLateEarlyOutPolicy, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _policies.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Late & early out policy deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmLateEarlyOutPolicy, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmLateEarlyOutPolicy, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmLateEarlyOutPolicy, CrudAction.Delete);
    }
}
