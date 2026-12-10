using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.CRM.Controllers;

[Area("CRM")]
[Authorize]
[RequireModule(ModuleKeys.Crm)]
public sealed class LeadStagesController : BaseController
{
    private readonly ILeadStagesService _leadStages;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeadStagesRequest> _validator;

    public LeadStagesController(
        ILeadStagesService leadStages,
        IPermissionService permissions,
        IValidator<LeadStagesRequest> validator)
    {
        _leadStages = leadStages;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeadStages, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("LeadStagesIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeadStages, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var rows = await _leadStages.GetAllAsync(cancellationToken);
        return Json(rows);
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeadStages, CrudAction.Create)]
    public async Task<IActionResult> Create(
        LeadStagesRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var created = await _leadStages.CreateAsync(request, cancellationToken);
        return Json(new
        {
            success = true,
            message = "Lead stage created.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeadStages, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        LeadStagesRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        await _leadStages.UpdateAsync(id, request, cancellationToken);
        return Json(new { success = true, message = "Lead stage updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeadStages, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _leadStages.DeleteAsync(id, cancellationToken);
        return Json(new { success = true, message = "Lead stage deleted." });
    }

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
        ViewBag.CanCreate = snapshot.Can(PageKeys.CrmLeadStages, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.CrmLeadStages, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.CrmLeadStages, CrudAction.Delete);
    }
}
