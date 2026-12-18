using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Sales;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.Sales.Controllers;

[Area("Sales")]
[Authorize]
[RequireModule(ModuleKeys.Sales)]
public sealed class CustomerCollectionsController : BaseController
{
    private readonly ISalesOrdersService _orders;
    private readonly IPermissionService _permissions;
    private readonly IValidator<CreateCustomerCollectionRequest> _collectionValidator;

    public CustomerCollectionsController(
        ISalesOrdersService orders,
        IPermissionService permissions,
        IValidator<CreateCustomerCollectionRequest> collectionValidator)
    {
        _orders = orders;
        _permissions = permissions;
        _collectionValidator = collectionValidator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesCustomerCollections, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);

        ViewBag.CanCreate = snapshot.Can(PageKeys.SalesCustomerCollections, CrudAction.Create);
        ViewBag.CanDelete = snapshot.Can(PageKeys.SalesCustomerCollections, CrudAction.Delete);

        var page = await _orders.GetCustomerCollectionsPageAsync(cancellationToken);
        return View("SalesCustomerCollectionsIndex", page);
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesCustomerCollections, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var collections = await _orders.GetAllCustomerCollectionsAsync(cancellationToken);
        return Json(collections);
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesCustomerCollections, CrudAction.Read)]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
    {
        var summary = await _orders.GetCustomerCollectionSummaryAsync(cancellationToken);
        return Json(summary);
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesCustomerCollections, CrudAction.Read)]
    public async Task<IActionResult> EligibleInvoices(CancellationToken cancellationToken)
    {
        var invoices = await _orders.GetEligibleCollectionInvoicesAsync(cancellationToken);
        return Json(invoices);
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesCustomerCollections, CrudAction.Read)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var collection = await _orders.GetCustomerCollectionAsync(id, cancellationToken);
        return collection is null ? NotFound() : Json(collection);
    }

    [HttpPost]
    [RequirePermission(PageKeys.SalesCustomerCollections, CrudAction.Create)]
    public async Task<IActionResult> Create(
        CreateCustomerCollectionRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_collectionValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        CustomerCollectionDto collection;
        try
        {
            collection = await _orders.CreateCustomerCollectionAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new
        {
            success = true,
            message = $"Collection {collection.CollectionNumber} recorded.",
            data = collection
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.SalesCustomerCollections, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _orders.DeleteCustomerCollectionAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Collection deleted." });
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

        return BadRequest(new
        {
            success = false,
            message = "Please fix the highlighted fields.",
            errors
        });
    }
}
