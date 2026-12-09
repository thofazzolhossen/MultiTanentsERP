using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM.DTOs;
using MultiTERP.Application.CRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.CRM.Controllers;

[Area("CRM")]
[Authorize]
[RequireModule(ModuleKeys.Crm)]
public sealed class LeadSourcesController : BaseController
{
    private readonly ILeadSourcesService _leadSources;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeadSourcesRequest> _validator;

    public LeadSourcesController(
        ILeadSourcesService leadSources,
        IPermissionService permissions,
        IValidator<LeadSourcesRequest> validator)
    {
        _leadSources = leadSources;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeadSources, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("LeadSourcesIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeadSources, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var leadSources = await _leadSources.GetAllAsync(cancellationToken);
        return Json(leadSources);
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeadSources, CrudAction.Create)]
    public async Task<IActionResult> Create(
        LeadSourcesRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var created = await _leadSources.CreateAsync(request, cancellationToken);
        return Json(new
        {
            success = true,
            message = "Lead source created.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeadSources, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        LeadSourcesRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        await _leadSources.UpdateAsync(id, request, cancellationToken);
        return Json(new { success = true, message = "Lead source updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeadSources, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _leadSources.DeleteAsync(id, cancellationToken);
        return Json(new { success = true, message = "Lead source deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.CrmLeadSources, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.CrmLeadSources, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.CrmLeadSources, CrudAction.Delete);
    }
}
