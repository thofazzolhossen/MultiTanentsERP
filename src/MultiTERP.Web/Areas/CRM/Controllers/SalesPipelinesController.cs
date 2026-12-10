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
public sealed class SalesPipelinesController : BaseController
{
    private readonly ISalesPipelinesService _salesPipelines;
    private readonly IPermissionService _permissions;
    private readonly IValidator<SalesPipelinesRequest> _validator;

    public SalesPipelinesController(
        ISalesPipelinesService salesPipelines,
        IPermissionService permissions,
        IValidator<SalesPipelinesRequest> validator)
    {
        _salesPipelines = salesPipelines;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmSalesPipelines, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("SalesPipelinesIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmSalesPipelines, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var salesPipelines = await _salesPipelines.GetAllAsync(cancellationToken);
        return Json(salesPipelines);
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmSalesPipelines, CrudAction.Create)]
    public async Task<IActionResult> Create(
        SalesPipelinesRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var created = await _salesPipelines.CreateAsync(request, cancellationToken);
        return Json(new
        {
            success = true,
            message = "Sales pipeline created.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmSalesPipelines, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        SalesPipelinesRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        await _salesPipelines.UpdateAsync(id, request, cancellationToken);
        return Json(new { success = true, message = "Sales pipeline updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.CrmSalesPipelines, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _salesPipelines.DeleteAsync(id, cancellationToken);
        return Json(new { success = true, message = "Sales pipeline deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.CrmSalesPipelines, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.CrmSalesPipelines, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.CrmSalesPipelines, CrudAction.Delete);
    }
}
