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
public sealed class LeadsController : BaseController
{
    private readonly ILeadService _leads;
    private readonly IPermissionService _permissions;
    private readonly IValidator<LeadRequest> _validator;

    public LeadsController(
        ILeadService leads,
        IPermissionService permissions,
        IValidator<LeadRequest> validator)
    {
        _leads = leads;
        _permissions = permissions;
        _validator = validator;
    }

    [RequirePermission(PageKeys.CrmLeads, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.CrmLeads, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.CrmLeads, CrudAction.Update);

        var leads = await _leads.GetAllAsync(cancellationToken);
        return View(leads);
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Create)]
    public IActionResult Create() => View(new LeadRequest());

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Create)]
    public async Task<IActionResult> Create(LeadRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            return View(model);
        }

        await _leads.CreateAsync(model, cancellationToken);
        TempData["Success"] = "Lead created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var lead = await _leads.GetAsync(id, cancellationToken);
        if (lead is null)
        {
            return NotFound();
        }

        return View(new LeadRequest
        {
            CompanyName = lead.CompanyName,
            ContactName = lead.ContactName,
            Email = lead.Email,
            Phone = lead.Phone,
            Status = lead.Status,
            EstimatedValue = lead.EstimatedValue,
            Notes = lead.Notes
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmLeads, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, LeadRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            return View(model);
        }

        await _leads.UpdateAsync(id, model, cancellationToken);
        TempData["Success"] = "Lead updated.";
        return RedirectToAction(nameof(Index));
    }
}
