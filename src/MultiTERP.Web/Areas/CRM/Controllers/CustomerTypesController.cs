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
    private readonly ICustomerTypesService _customerTypes;
    private readonly IPermissionService _permissions;
    private readonly IValidator<CustomerTypesRequest> _validator;

    public CustomerTypesController(
        ICustomerTypesService customerTypes,
        IPermissionService permissions,
        IValidator<CustomerTypesRequest> validator)
    {
        _customerTypes = customerTypes;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("CustomerTypesIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var customerTypes = await _customerTypes.GetAllAsync(cancellationToken);
        return Json(customerTypes);
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Create)]
    public async Task<IActionResult> Create(
        CustomerTypesRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var created = await _customerTypes.CreateAsync(request, cancellationToken);
        return Json(new
        {
            success = true,
            message = "Customer type created.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        CustomerTypesRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        await _customerTypes.UpdateAsync(id, request, cancellationToken);
        return Json(new { success = true, message = "Customer type updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _customerTypes.DeleteAsync(id, cancellationToken);
        return Json(new { success = true, message = "Customer type deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Delete);
    }
}
