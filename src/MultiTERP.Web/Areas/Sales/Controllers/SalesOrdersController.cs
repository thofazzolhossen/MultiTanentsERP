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
public sealed class SalesOrdersController : BaseController
{
    private readonly ISalesOrdersService _orders;
    private readonly IPermissionService _permissions;
    private readonly IValidator<SalesOrderRequest> _orderValidator;
    private readonly IValidator<CreateSalesInvoiceRequest> _invoiceValidator;

    public SalesOrdersController(
        ISalesOrdersService orders,
        IPermissionService permissions,
        IValidator<SalesOrderRequest> orderValidator,
        IValidator<CreateSalesInvoiceRequest> invoiceValidator)
    {
        _orders = orders;
        _permissions = permissions;
        _orderValidator = orderValidator;
        _invoiceValidator = invoiceValidator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesOrders, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);

        ViewBag.CanCreate = snapshot.Can(PageKeys.SalesOrders, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.SalesOrders, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.SalesOrders, CrudAction.Delete);

        var page = await _orders.GetPageAsync(cancellationToken);
        return View("SalesOrdersIndex", page);
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesOrders, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var orders = await _orders.GetAllAsync(cancellationToken);
        return Json(orders);
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesOrders, CrudAction.Read)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var order = await _orders.GetAsync(id, cancellationToken);
        return order is null ? NotFound() : Json(order);
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesOrders, CrudAction.Read)]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
    {
        var summary = await _orders.GetSummaryAsync(cancellationToken);
        return Json(summary);
    }

    [HttpPost]
    [RequirePermission(PageKeys.SalesOrders, CrudAction.Create)]
    public async Task<IActionResult> Create(
        SalesOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_orderValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        SalesOrderDto created;
        try
        {
            created = await _orders.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new
        {
            success = true,
            message = $"Sales order {created.OrderNumber} saved.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.SalesOrders, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        SalesOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_orderValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _orders.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Sales order updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.SalesOrders, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _orders.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Sales order deleted." });
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesOrders, CrudAction.Read)]
    public async Task<IActionResult> GetInvoice(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await _orders.GetInvoiceAsync(id, cancellationToken);
        return invoice is null ? NotFound() : Json(invoice);
    }

    [HttpPost]
    [RequirePermission(PageKeys.SalesOrders, CrudAction.Create)]
    public async Task<IActionResult> CreateInvoice(
        Guid id,
        CreateSalesInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_invoiceValidator, request, cancellationToken))
        {
            return ValidationError();
        }

        SalesInvoiceDto invoice;
        try
        {
            invoice = await _orders.CreateInvoiceAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new
        {
            success = true,
            message = $"{invoice.TypeLabel} {invoice.InvoiceNumber} created.",
            data = invoice
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.SalesOrders, CrudAction.Delete)]
    public async Task<IActionResult> DeleteInvoice(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _orders.DeleteInvoiceAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Invoice deleted." });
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
