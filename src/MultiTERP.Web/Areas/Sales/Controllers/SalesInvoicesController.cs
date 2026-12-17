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
public sealed class SalesInvoicesController : BaseController
{
    private readonly ISalesOrdersService _orders;
    private readonly IPermissionService _permissions;
    private readonly IValidator<CreateSalesInvoiceRequest> _invoiceValidator;

    public SalesInvoicesController(
        ISalesOrdersService orders,
        IPermissionService permissions,
        IValidator<CreateSalesInvoiceRequest> invoiceValidator)
    {
        _orders = orders;
        _permissions = permissions;
        _invoiceValidator = invoiceValidator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesInvoices, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);

        ViewBag.CanCreate = snapshot.Can(PageKeys.SalesInvoices, CrudAction.Create);
        ViewBag.CanDelete = snapshot.Can(PageKeys.SalesInvoices, CrudAction.Delete);

        var page = await _orders.GetInvoicesPageAsync(cancellationToken);
        return View("SalesInvoicesIndex", page);
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesInvoices, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var invoices = await _orders.GetAllInvoicesAsync(cancellationToken);
        return Json(invoices);
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesInvoices, CrudAction.Read)]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
    {
        var summary = await _orders.GetInvoiceSummaryAsync(cancellationToken);
        return Json(summary);
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesInvoices, CrudAction.Read)]
    public async Task<IActionResult> EligibleOrders(CancellationToken cancellationToken)
    {
        var orders = await _orders.GetEligibleInvoiceOrdersAsync(cancellationToken);
        return Json(orders);
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesInvoices, CrudAction.Read)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await _orders.GetInvoiceAsync(id, cancellationToken);
        return invoice is null ? NotFound() : Json(invoice);
    }

    [HttpGet]
    [RequirePermission(PageKeys.SalesInvoices, CrudAction.Read)]
    public async Task<IActionResult> GetOrder(Guid id, CancellationToken cancellationToken)
    {
        var order = await _orders.GetAsync(id, cancellationToken);
        return order is null ? NotFound() : Json(order);
    }

    [HttpPost]
    [RequirePermission(PageKeys.SalesInvoices, CrudAction.Create)]
    public async Task<IActionResult> Create(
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
    [RequirePermission(PageKeys.SalesInvoices, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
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
