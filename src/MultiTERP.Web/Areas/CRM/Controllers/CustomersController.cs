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
public sealed class CustomersController : BaseController
{
    private readonly ICustomerService _customers;
    private readonly IPermissionService _permissions;
    private readonly IValidator<CustomerRequest> _validator;

    public CustomersController(
        ICustomerService customers,
        IPermissionService permissions,
        IValidator<CustomerRequest> validator)
    {
        _customers = customers;
        _permissions = permissions;
        _validator = validator;
    }

    [RequirePermission(PageKeys.CrmCustomers, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        var customers = await _customers.GetAllAsync(cancellationToken);
        return View(customers);
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmCustomers, CrudAction.Create)]
    public IActionResult Create() => View(new CustomerRequest());

    [HttpPost]
    [RequirePermission(PageKeys.CrmCustomers, CrudAction.Create)]
    public async Task<IActionResult> Create(CustomerRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            return View(model);
        }

        await _customers.CreateAsync(model, cancellationToken);
        TempData["Success"] = "Customer created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmCustomers, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var customer = await _customers.GetAsync(id, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        return View(new CustomerRequest
        {
            Name = customer.Name,
            Email = customer.Email,
            Phone = customer.Phone,
            Website = customer.Website,
            Industry = customer.Industry,
            Notes = customer.Notes,
            IsActive = customer.IsActive
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmCustomers, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, CustomerRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            return View(model);
        }

        await _customers.UpdateAsync(id, model, cancellationToken);
        TempData["Success"] = "Customer updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmCustomers, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _customers.DeleteAsync(id, cancellationToken);
        TempData["Success"] = "Customer deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.CrmCustomers, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.CrmCustomers, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.CrmCustomers, CrudAction.Delete);
    }
}
