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
public sealed class CustomerTypesController : BaseController
{
    private readonly ICustomerTypeService _customerTypes;
    private readonly IPermissionService _permissions;
    private readonly IValidator<CustomerTypeRequest> _validator;

    public CustomerTypesController(
        ICustomerTypeService customerTypes,
        IPermissionService permissions,
        IValidator<CustomerTypeRequest> validator)
    {
        _customerTypes = customerTypes;
        _permissions = permissions;
        _validator = validator;
    }

    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        var customerTypes = await _customerTypes.GetAllAsync(cancellationToken);
        return View(customerTypes);
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Create)]
    public IActionResult Create() => View(new CustomerTypeRequest());

    [HttpPost]
    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Create)]
    public async Task<IActionResult> Create(CustomerTypeRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            return View(model);
        }

        await _customerTypes.CreateAsync(model, cancellationToken);
        TempData["Success"] = "Customer type created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var customerType = await _customerTypes.GetAsync(id, cancellationToken);
        if (customerType is null)
        {
            return NotFound();
        }

        return View(new CustomerTypeRequest
        {
            Name = customerType.Name,
            Description = customerType.Description,
            IsActive = customerType.IsActive
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, CustomerTypeRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            return View(model);
        }

        await _customerTypes.UpdateAsync(id, model, cancellationToken);
        TempData["Success"] = "Customer type updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _customerTypes.DeleteAsync(id, cancellationToken);
        TempData["Success"] = "Customer type deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Delete);
    }
}
