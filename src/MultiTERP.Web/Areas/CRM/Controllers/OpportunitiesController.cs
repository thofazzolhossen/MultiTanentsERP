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
public sealed class OpportunitiesController : BaseController
{
    private readonly IOpportunityService _opportunities;
    private readonly ICustomerService _customers;
    private readonly IPermissionService _permissions;
    private readonly IValidator<OpportunityRequest> _validator;

    public OpportunitiesController(
        IOpportunityService opportunities,
        ICustomerService customers,
        IPermissionService permissions,
        IValidator<OpportunityRequest> validator)
    {
        _opportunities = opportunities;
        _customers = customers;
        _permissions = permissions;
        _validator = validator;
    }

    [RequirePermission(PageKeys.CrmOpportunities, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.CrmOpportunities, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.CrmOpportunities, CrudAction.Update);

        var opportunities = await _opportunities.GetAllAsync(cancellationToken);
        return View(opportunities);
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmOpportunities, CrudAction.Create)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await LoadCustomersAsync(cancellationToken);
        return View(new OpportunityRequest());
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmOpportunities, CrudAction.Create)]
    public async Task<IActionResult> Create(OpportunityRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            await LoadCustomersAsync(cancellationToken);
            return View(model);
        }

        await _opportunities.CreateAsync(model, cancellationToken);
        TempData["Success"] = "Opportunity created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmOpportunities, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var opportunity = await _opportunities.GetAsync(id, cancellationToken);
        if (opportunity is null)
        {
            return NotFound();
        }

        await LoadCustomersAsync(cancellationToken);
        return View(new OpportunityRequest
        {
            CustomerId = opportunity.CustomerId,
            Name = opportunity.Name,
            Amount = opportunity.Amount,
            Stage = opportunity.Stage,
            ExpectedCloseDate = opportunity.ExpectedCloseDate,
            Notes = opportunity.Notes
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmOpportunities, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, OpportunityRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            await LoadCustomersAsync(cancellationToken);
            return View(model);
        }

        await _opportunities.UpdateAsync(id, model, cancellationToken);
        TempData["Success"] = "Opportunity updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCustomersAsync(CancellationToken cancellationToken)
    {
        ViewBag.Customers = await _customers.GetAllAsync(cancellationToken);
    }
}
