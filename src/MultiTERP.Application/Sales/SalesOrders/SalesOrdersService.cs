using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Domain.CRM.Entities;
using MultiTERP.Domain.Sales.Entities;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Sales;

/// <summary>
/// Sales orders raised from quotations, plus the partial/full invoicing
/// rules that keep cumulative billed quantities and amounts within the order.
/// </summary>
public sealed class SalesOrdersService : ISalesOrdersService
{
    private static readonly System.Text.RegularExpressions.Regex EmailPattern = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        System.Text.RegularExpressions.RegexOptions.Compiled |
        System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly ISalesInvoicePdfRenderer _invoiceRenderer;
    private readonly ISalesInvoiceDeliveryService _invoiceDelivery;

    public SalesOrdersService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        ISalesInvoicePdfRenderer invoiceRenderer,
        ISalesInvoiceDeliveryService invoiceDelivery)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _invoiceRenderer = invoiceRenderer;
        _invoiceDelivery = invoiceDelivery;
    }

    public async Task<SalesOrdersPageDto> GetPageAsync(CancellationToken cancellationToken = default)
    {
        var today = _clock.UtcNow.Date;
        var summary = await GetSummaryAsync(cancellationToken);

        var quotations = await _db.CrmSalesDocuments
            .AsNoTracking()
            .Include(x => x.Items)
            .Where(x => x.DocumentType == SalesDocumentType.Quotation)
            .OrderByDescending(x => x.CreationTime)
            .Take(250)
            .ToListAsync(cancellationToken);

        var quotationLinks = await _db.SalesOrders
            .AsNoTracking()
            .Where(x => x.QuotationId != null)
            .Select(x => x.QuotationId!.Value)
            .ToListAsync(cancellationToken);

        var orderCounts = quotationLinks
            .GroupBy(x => x)
            .ToDictionary(group => group.Key, group => group.Count());

        var quotationOptions = quotations
            .Select(quotation => new SalesOrderQuotationOptionDto(
                Id: quotation.Id,
                DocumentNumber: quotation.DocumentNumber,
                Title: quotation.Title,
                CustomerName: quotation.CustomerName,
                CompanyName: quotation.CompanyName,
                CustomerEmail: quotation.CustomerEmail,
                CustomerPhone: quotation.CustomerPhone,
                CustomerAddress: quotation.CustomerAddress,
                LeadId: quotation.LeadId,
                IssueDate: quotation.IssueDate,
                Currency: quotation.Currency,
                Notes: quotation.Notes,
                Terms: quotation.Terms,
                DiscountAmount: quotation.DiscountAmount,
                TaxPercent: quotation.TaxPercent,
                Subtotal: quotation.Subtotal,
                TaxAmount: quotation.TaxAmount,
                Total: quotation.Total,
                OrderCount: orderCounts.GetValueOrDefault(quotation.Id),
                Items: quotation.Items
                    .OrderBy(item => item.Position)
                    .Select(item => new SalesOrderQuotationItemOptionDto(
                        Description: item.Description,
                        Quantity: item.Quantity,
                        UnitPrice: item.UnitPrice,
                        LineTotal: item.LineTotal))
                    .ToList()))
            .ToList();

        var services = await _db.Services
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new SalesOrderServiceOptionDto(x.Id, x.Name, x.Description))
            .ToListAsync(cancellationToken);

        return new SalesOrdersPageDto(
            Summary: summary,
            Quotations: quotationOptions,
            Services: services,
            DefaultIssueDate: today,
            DefaultDeliveryDate: today.AddDays(7),
            DefaultDueDate: today.AddDays(14));
    }

    public async Task<SalesOrderSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        // Aggregate in SQL instead of materialising every order row on each
        // dashboard/grid refresh.
        var aggregate = await _db.SalesOrders
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new SalesOrderSummaryAggregate(
                g.Count(),
                g.Count(x => x.Status == SalesOrderStatus.Draft),
                g.Count(x => x.Status == SalesOrderStatus.Confirmed),
                g.Count(x => x.Status == SalesOrderStatus.PartiallyInvoiced),
                g.Count(x => x.Status == SalesOrderStatus.FullyInvoiced),
                g.Count(x => x.Status == SalesOrderStatus.Cancelled),
                g.Sum(x => x.Status != SalesOrderStatus.Cancelled ? x.Total : 0m),
                g.Sum(x => x.Status != SalesOrderStatus.Cancelled ? x.InvoicedTotal : 0m)))
            .FirstOrDefaultAsync(cancellationToken);

        return BuildSummary(aggregate ?? SalesOrderSummaryAggregate.Empty);
    }

    public async Task<IReadOnlyList<SalesOrderListDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var orders = await _db.SalesOrders
            .AsNoTracking()
            .OrderByDescending(x => x.CreationTime)
            .Select(x => new
            {
                Order = x,
                InvoiceCount = x.Invoices.Count,
                DueInvoiceCount = _db.SalesInvoices
                    .Where(invoice => invoice.SalesOrderId == x.Id)
                    .Count(invoice =>
                        invoice.Total - (_db.CustomerCollectionAllocations
                            .Where(allocation => allocation.SalesInvoiceId == invoice.Id)
                            .Sum(allocation => (decimal?)allocation.AllocatedAmount) ?? 0m) > 0m)
            })
            .ToListAsync(cancellationToken);

        return orders
            .Select(row => MapList(row.Order, row.InvoiceCount, row.DueInvoiceCount))
            .ToList();
    }

    public async Task<SalesOrderDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.SalesOrders
            .AsNoTracking()
            .Include(x => x.Items)
            .Include(x => x.Invoices)
                .ThenInclude(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity is null)
        {
            return null;
        }

        var allocatedByInvoice = await GetInvoiceAllocationTotalsAsync(
            entity.Invoices.Select(invoice => invoice.Id),
            cancellationToken);
        var preparedBy = await LoadPreparedByAsync(entity.CreatorId, cancellationToken);
        return Map(entity, preparedBy, allocatedByInvoice);
    }

    public async Task<SalesOrderDto> CreateAsync(
        SalesOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureLeadExistsAsync(request.LeadId, cancellationToken);
        var quotation = await LoadQuotationAsync(request.QuotationId, cancellationToken);

        var now = _clock.UtcNow;
        var issueDate = NormalizeDate(request.IssueDate, now.Date);

        var entity = new SalesOrders
        {
            TenantId = _currentUser.TenantId,
            OrderNumber = await NextOrderNumberAsync(issueDate.Year, cancellationToken),
            QuotationId = quotation?.Id,
            QuotationNumber = quotation?.DocumentNumber,
            Status = SalesOrderStatus.Draft,
            CreationTime = now,
            CreatorId = _currentUser.UserId
        };

        ApplyFields(entity, request, issueDate);

        if (request.Status is SalesOrderStatus.Draft or SalesOrderStatus.Confirmed)
        {
            entity.Status = request.Status;
        }

        var items = BuildItems(entity, request, now);
        entity.Items = items;
        ApplyTotals(entity, items, request);

        _db.SalesOrders.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        var preparedBy = await LoadPreparedByAsync(entity.CreatorId, cancellationToken);
        return Map(entity, preparedBy);
    }

    public async Task UpdateAsync(
        Guid id,
        SalesOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureLeadExistsAsync(request.LeadId, cancellationToken);
        var quotation = await LoadQuotationAsync(request.QuotationId, cancellationToken);

        var entity = await _db.SalesOrders
            .Include(x => x.Items)
            .Include(x => x.Invoices)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(SalesOrders), id);

        if (entity.Status == SalesOrderStatus.Cancelled)
        {
            throw new ValidationAppException("Cancelled sales orders cannot be edited.");
        }

        if (entity.Invoices.Count > 0 ||
            entity.InvoicedTotal > 0m ||
            entity.Items.Any(item => item.InvoicedQuantity > 0m))
        {
            throw new ValidationAppException(
                "Sales orders with invoices cannot be edited. Delete the invoices first.");
        }

        var now = _clock.UtcNow;
        var issueDate = NormalizeDate(request.IssueDate, now.Date);

        entity.QuotationId = quotation?.Id;
        entity.QuotationNumber = quotation?.DocumentNumber;
        ApplyFields(entity, request, issueDate);

        if (request.Status is SalesOrderStatus.Draft or SalesOrderStatus.Confirmed or SalesOrderStatus.Cancelled)
        {
            entity.Status = request.Status;
        }

        foreach (var oldItem in entity.Items.ToList())
        {
            _db.SalesOrderItems.Remove(oldItem);
        }

        var newItems = BuildItems(entity, request, now);
        foreach (var item in newItems)
        {
            _db.SalesOrderItems.Add(item);
        }

        entity.Items = newItems;
        ApplyTotals(entity, newItems, request);

        entity.LastModificationTime = now;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.SalesOrders
            .Include(x => x.Items)
            .Include(x => x.Invoices)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(SalesOrders), id);

        if (entity.Invoices.Count > 0)
        {
            throw new ValidationAppException(
                "Sales orders with invoices cannot be deleted. Delete the invoices first.");
        }

        var now = _clock.UtcNow;
        entity.IsDeleted = true;
        entity.DeleterId = _currentUser.UserId;
        entity.DeletionTime = now;
        entity.LastModificationTime = now;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        foreach (var item in entity.Items)
        {
            item.IsDeleted = true;
            item.DeleterId = _currentUser.UserId;
            item.DeletionTime = now;
            item.LastModificationTime = now;
            item.LastModifierId = _currentUser.UserId;
            item.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<SalesInvoiceDto?> GetInvoiceAsync(
        Guid invoiceId,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _db.SalesInvoices
            .AsNoTracking()
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == invoiceId, cancellationToken);

        if (invoice is null)
        {
            return null;
        }

        var order = await _db.SalesOrders
            .AsNoTracking()
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == invoice.SalesOrderId, cancellationToken);

        var allocatedByInvoice = await GetInvoiceAllocationTotalsAsync([invoice.Id], cancellationToken);
        var preparedBy = await LoadPreparedByAsync(order?.CreatorId ?? invoice.CreatorId, cancellationToken);
        return MapInvoice(
            invoice,
            order,
            preparedBy,
            allocatedByInvoice.GetValueOrDefault(invoice.Id));
    }

    public async Task<IReadOnlyList<SalesInvoiceListDto>> GetAllInvoicesAsync(
        CancellationToken cancellationToken = default)
    {
        // Project only the grid columns plus the line count. Loading every
        // invoice item row is what made large registers slow or time out.
        var invoices = await _db.SalesInvoices
            .AsNoTracking()
            .OrderByDescending(x => x.IssueDate)
            .ThenByDescending(x => x.CreationTime)
            .Select(x => new { Invoice = x, ItemCount = x.Items.Count })
            .ToListAsync(cancellationToken);

        if (invoices.Count == 0)
        {
            return [];
        }

        var orderIds = invoices
            .Select(x => x.Invoice.SalesOrderId)
            .Distinct()
            .ToList();

        var orderRows = await _db.SalesOrders
            .AsNoTracking()
            .Where(x => orderIds.Contains(x.Id))
            .Select(x => new
            {
                x.Id,
                x.Title,
                x.CustomerName,
                x.CompanyName,
                x.CustomerEmail,
                x.CustomerPhone
            })
            .ToListAsync(cancellationToken);

        var orders = orderRows.ToDictionary(x => x.Id);
        var allocations = await GetInvoiceAllocationTotalsAsync(
            invoices.Select(row => row.Invoice.Id),
            cancellationToken);

        return invoices
            .Select(row =>
            {
                orders.TryGetValue(row.Invoice.SalesOrderId, out var order);
                return MapInvoiceList(
                    row.Invoice,
                    row.ItemCount,
                    order?.Title ?? string.Empty,
                    order?.CustomerName ?? string.Empty,
                    order?.CompanyName,
                    order?.CustomerEmail,
                    order?.CustomerPhone,
                    allocations.GetValueOrDefault(row.Invoice.Id));
            })
            .ToList();
    }

    public async Task<SalesInvoiceSummaryDto> GetInvoiceSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        // Aggregate on the database so the summary stays a single fast query
        // regardless of how many invoices the tenant has.
        var aggregate = await _db.SalesInvoices
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new SalesInvoiceSummaryAggregate(
                g.Count(),
                g.Count(x => x.IsFullInvoice),
                g.Sum(x => x.Total),
                g.Sum(x => x.IsFullInvoice ? x.Total : 0m),
                g.Sum(x => !x.IsFullInvoice ? x.Total : 0m),
                g.Sum(x => x.TaxAmount),
                g.Sum(x => x.DiscountAmount)))
            .FirstOrDefaultAsync(cancellationToken);

        return BuildInvoiceSummary(aggregate ?? SalesInvoiceSummaryAggregate.Empty);
    }

    public async Task<IReadOnlyList<SalesInvoiceOrderOptionDto>> GetEligibleInvoiceOrdersAsync(
        CancellationToken cancellationToken = default)
    {
        // Filter and project server-side instead of loading every order and its
        // items just to find the remaining quantities.
        var orders = await _db.SalesOrders
            .AsNoTracking()
            .Where(x => x.Status != SalesOrderStatus.Cancelled)
            .OrderByDescending(x => x.CreationTime)
            .Select(x => new
            {
                x.Id,
                x.OrderNumber,
                x.Title,
                x.CustomerName,
                x.CompanyName,
                x.Status,
                x.Currency,
                x.Total,
                x.InvoicedTotal,
                RemainingLineCount = x.Items.Count(item => item.Quantity > item.InvoicedQuantity)
            })
            .Where(x => x.RemainingLineCount > 0)
            .ToListAsync(cancellationToken);

        return orders
            .Select(order => new SalesInvoiceOrderOptionDto(
                Id: order.Id,
                OrderNumber: order.OrderNumber,
                Title: order.Title,
                CustomerName: order.CustomerName,
                CompanyName: order.CompanyName,
                Status: order.Status,
                StatusLabel: order.Status.ToLabel(),
                StatusTone: order.Status.ToTone(),
                Currency: order.Currency,
                Total: order.Total,
                InvoicedTotal: order.InvoicedTotal,
                RemainingAmount: Math.Max(
                    0m,
                    decimal.Round(order.Total - order.InvoicedTotal, 2, MidpointRounding.AwayFromZero)),
                RemainingLineCount: order.RemainingLineCount))
            .ToList();
    }

    public async Task<SalesInvoicesPageDto> GetInvoicesPageAsync(
        CancellationToken cancellationToken = default)
    {
        var today = _clock.UtcNow.Date;
        var summary = await GetInvoiceSummaryAsync(cancellationToken);
        var eligibleOrders = await GetEligibleInvoiceOrdersAsync(cancellationToken);

        return new SalesInvoicesPageDto(
            Summary: summary,
            EligibleOrders: eligibleOrders,
            DefaultIssueDate: today,
            DefaultDueDate: today.AddDays(14));
    }

    public async Task<SalesInvoiceDto> CreateInvoiceAsync(
        Guid salesOrderId,
        CreateSalesInvoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        var order = await _db.SalesOrders
            .Include(x => x.Items)
            .Include(x => x.Invoices)
            .FirstOrDefaultAsync(x => x.Id == salesOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(SalesOrders), salesOrderId);

        if (order.Status == SalesOrderStatus.Cancelled)
        {
            throw new ValidationAppException("Cancelled sales orders cannot be invoiced.");
        }

        var isFullMode = string.Equals(request.Mode?.Trim(), "Full", StringComparison.OrdinalIgnoreCase);
        var isPartialMode = string.Equals(request.Mode?.Trim(), "Partial", StringComparison.OrdinalIgnoreCase);

        if (!isFullMode && !isPartialMode)
        {
            throw new ValidationAppException("Choose Partial or Full invoicing.");
        }

        var orderItems = order.Items.OrderBy(item => item.Position).ToList();
        var requestedQuantities = new Dictionary<Guid, decimal>();

        if (isFullMode)
        {
            foreach (var item in orderItems)
            {
                var remaining = decimal.Round(item.Quantity - item.InvoicedQuantity, 2, MidpointRounding.AwayFromZero);
                if (remaining > 0m)
                {
                    requestedQuantities[item.Id] = remaining;
                }
            }

            if (requestedQuantities.Count == 0)
            {
                throw new ValidationAppException("This sales order has already been fully invoiced.");
            }
        }
        else
        {
            if (request.Items.Count == 0)
            {
                throw new ValidationAppException("Add at least one quantity to invoice.");
            }

            foreach (var line in request.Items)
            {
                var orderItem = orderItems.FirstOrDefault(item => item.Id == line.SalesOrderItemId)
                    ?? throw new ValidationAppException("Choose an order line from this sales order.");

                var quantity = decimal.Round(line.Quantity, 2, MidpointRounding.AwayFromZero);
                if (quantity <= 0m)
                {
                    throw new ValidationAppException("Invoice quantity must be greater than zero.");
                }

                requestedQuantities[orderItem.Id] = requestedQuantities.GetValueOrDefault(orderItem.Id) + quantity;
            }

            foreach (var (itemId, quantity) in requestedQuantities)
            {
                var orderItem = orderItems.First(item => item.Id == itemId);
                var remaining = decimal.Round(orderItem.Quantity - orderItem.InvoicedQuantity, 2, MidpointRounding.AwayFromZero);

                if (quantity > remaining)
                {
                    throw new ValidationAppException(
                        $"Invoice quantity for '{orderItem.Description}' cannot exceed the remaining {remaining:0.##}.");
                }
            }
        }

        var now = _clock.UtcNow;
        var issueDate = NormalizeDate(request.IssueDate, now.Date);
        var tenantId = order.TenantId ?? _currentUser.TenantId;

        var invoice = new SalesInvoices
        {
            TenantId = tenantId,
            SalesOrderId = order.Id,
            SalesOrderNumber = order.OrderNumber,
            InvoiceNumber = await NextInvoiceNumberAsync(issueDate.Year, cancellationToken),
            IssueDate = issueDate,
            DueDate = request.DueDate?.Date,
            Currency = order.Currency,
            Notes = Clean(request.Notes),
            CreationTime = now,
            CreatorId = _currentUser.UserId
        };

        var invoiceItems = new List<SalesInvoiceItems>();
        var position = 1;

        foreach (var orderItem in orderItems)
        {
            if (!requestedQuantities.TryGetValue(orderItem.Id, out var quantity) || quantity <= 0m)
            {
                continue;
            }

            var lineTotal = decimal.Round(quantity * orderItem.UnitPrice, 2, MidpointRounding.AwayFromZero);
            invoiceItems.Add(new SalesInvoiceItems
            {
                TenantId = tenantId,
                SalesInvoiceId = invoice.Id,
                SalesOrderItemId = orderItem.Id,
                Position = position++,
                Description = orderItem.Description,
                Quantity = quantity,
                UnitPrice = orderItem.UnitPrice,
                LineTotal = lineTotal,
                CreationTime = now,
                CreatorId = _currentUser.UserId
            });
        }

        var subtotal = decimal.Round(invoiceItems.Sum(item => item.LineTotal), 2, MidpointRounding.AwayFromZero);
        var completesOrder = orderItems.All(item =>
        {
            var quantity = requestedQuantities.GetValueOrDefault(item.Id);
            return decimal.Round(item.InvoicedQuantity + quantity, 2, MidpointRounding.AwayFromZero) >= item.Quantity;
        });

        var remainingDiscount = Math.Max(0m, decimal.Round(order.DiscountAmount - order.InvoicedDiscountAmount, 2, MidpointRounding.AwayFromZero));
        var remainingTax = Math.Max(0m, decimal.Round(order.TaxAmount - order.InvoicedTaxAmount, 2, MidpointRounding.AwayFromZero));
        var remainingTotal = Math.Max(0m, decimal.Round(order.Total - order.InvoicedTotal, 2, MidpointRounding.AwayFromZero));
        var taxPercent = decimal.Round(Math.Clamp(order.TaxPercent, 0m, 100m), 2, MidpointRounding.AwayFromZero);

        decimal discountAmount;
        decimal taxAmount;
        decimal total;

        if (isFullMode || completesOrder)
        {
            discountAmount = Math.Min(remainingDiscount, subtotal);
            taxAmount = remainingTax;
            total = decimal.Round(subtotal - discountAmount + taxAmount, 2, MidpointRounding.AwayFromZero);

            if (total > remainingTotal)
            {
                var excess = total - remainingTotal;
                var taxReduction = Math.Min(taxAmount, excess);
                taxAmount -= taxReduction;
                excess -= taxReduction;
                if (excess > 0m)
                {
                    discountAmount = Math.Max(0m, discountAmount - excess);
                }

                total = decimal.Round(subtotal - discountAmount + taxAmount, 2, MidpointRounding.AwayFromZero);
            }
        }
        else
        {
            discountAmount = order.Subtotal > 0m
                ? decimal.Round(order.DiscountAmount * (subtotal / order.Subtotal), 2, MidpointRounding.AwayFromZero)
                : 0m;
            discountAmount = Math.Min(Math.Min(discountAmount, remainingDiscount), subtotal);
            discountAmount = Math.Max(0m, discountAmount);

            taxAmount = decimal.Round((subtotal - discountAmount) * taxPercent / 100m, 2, MidpointRounding.AwayFromZero);
            taxAmount = Math.Max(0m, Math.Min(taxAmount, remainingTax));

            total = decimal.Round(subtotal - discountAmount + taxAmount, 2, MidpointRounding.AwayFromZero);

            if (total > remainingTotal)
            {
                var excess = total - remainingTotal;
                var taxReduction = Math.Min(taxAmount, excess);
                taxAmount -= taxReduction;
                excess -= taxReduction;
                if (excess > 0m)
                {
                    var discountReduction = Math.Min(discountAmount, excess);
                    discountAmount -= discountReduction;
                }

                total = decimal.Round(subtotal - discountAmount + taxAmount, 2, MidpointRounding.AwayFromZero);
            }
        }

        invoice.Subtotal = subtotal;
        invoice.DiscountAmount = discountAmount;
        invoice.TaxPercent = taxPercent;
        invoice.TaxAmount = taxAmount;
        invoice.Total = total;
        invoice.IsFullInvoice = isFullMode || completesOrder;
        invoice.Items = invoiceItems;

        _db.SalesInvoices.Add(invoice);

        foreach (var invoiceItem in invoiceItems)
        {
            var orderItem = orderItems.First(item => item.Id == invoiceItem.SalesOrderItemId);
            orderItem.InvoicedQuantity = decimal.Round(
                orderItem.InvoicedQuantity + invoiceItem.Quantity,
                2,
                MidpointRounding.AwayFromZero);
            orderItem.InvoicedAmount = decimal.Round(
                orderItem.InvoicedAmount + invoiceItem.LineTotal,
                2,
                MidpointRounding.AwayFromZero);
            orderItem.LastModificationTime = now;
            orderItem.LastModifierId = _currentUser.UserId;
            orderItem.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }

        order.InvoicedSubtotal = decimal.Round(order.InvoicedSubtotal + invoice.Subtotal, 2, MidpointRounding.AwayFromZero);
        order.InvoicedDiscountAmount = decimal.Round(order.InvoicedDiscountAmount + invoice.DiscountAmount, 2, MidpointRounding.AwayFromZero);
        order.InvoicedTaxAmount = decimal.Round(order.InvoicedTaxAmount + invoice.TaxAmount, 2, MidpointRounding.AwayFromZero);
        order.InvoicedTotal = decimal.Round(order.InvoicedTotal + invoice.Total, 2, MidpointRounding.AwayFromZero);

        var fullyInvoiced = orderItems.All(item => item.InvoicedQuantity >= item.Quantity);
        if (fullyInvoiced)
        {
            order.Status = SalesOrderStatus.FullyInvoiced;
            invoice.IsFullInvoice = true;
        }
        else
        {
            order.Status = SalesOrderStatus.PartiallyInvoiced;
        }

        order.LastModificationTime = now;
        order.LastModifierId = _currentUser.UserId;
        order.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
        var preparedBy = await LoadPreparedByAsync(order.CreatorId, cancellationToken);
        return MapInvoice(invoice, order, preparedBy, 0m);
    }

    public async Task DeleteInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var invoice = await _db.SalesInvoices
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == invoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(SalesInvoices), invoiceId);

        var allocations = await _db.CustomerCollectionAllocations
            .Where(x => x.SalesInvoiceId == invoiceId)
            .ToListAsync(cancellationToken);

        if (allocations.Count > 0)
        {
            throw new ValidationAppException(
                "Sales invoices with customer collection allocations cannot be deleted. Delete the customer collection first.");
        }

        var order = await _db.SalesOrders
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == invoice.SalesOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(SalesOrders), invoice.SalesOrderId);

        var now = _clock.UtcNow;

        foreach (var invoiceItem in invoice.Items)
        {
            var orderItem = order.Items.FirstOrDefault(item => item.Id == invoiceItem.SalesOrderItemId);
            if (orderItem is not null)
            {
                orderItem.InvoicedQuantity = Math.Max(
                    0m,
                    decimal.Round(orderItem.InvoicedQuantity - invoiceItem.Quantity, 2, MidpointRounding.AwayFromZero));
                orderItem.InvoicedAmount = Math.Max(
                    0m,
                    decimal.Round(orderItem.InvoicedAmount - invoiceItem.LineTotal, 2, MidpointRounding.AwayFromZero));
                orderItem.LastModificationTime = now;
                orderItem.LastModifierId = _currentUser.UserId;
                orderItem.ConcurrencyStamp = Guid.NewGuid().ToString("N");
            }

            invoiceItem.IsDeleted = true;
            invoiceItem.DeleterId = _currentUser.UserId;
            invoiceItem.DeletionTime = now;
            invoiceItem.LastModificationTime = now;
            invoiceItem.LastModifierId = _currentUser.UserId;
            invoiceItem.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }

        order.InvoicedSubtotal = Math.Max(0m, decimal.Round(order.InvoicedSubtotal - invoice.Subtotal, 2, MidpointRounding.AwayFromZero));
        order.InvoicedDiscountAmount = Math.Max(0m, decimal.Round(order.InvoicedDiscountAmount - invoice.DiscountAmount, 2, MidpointRounding.AwayFromZero));
        order.InvoicedTaxAmount = Math.Max(0m, decimal.Round(order.InvoicedTaxAmount - invoice.TaxAmount, 2, MidpointRounding.AwayFromZero));
        order.InvoicedTotal = Math.Max(0m, decimal.Round(order.InvoicedTotal - invoice.Total, 2, MidpointRounding.AwayFromZero));

        var hasInvoicedQuantity = order.Items.Any(item => item.InvoicedQuantity > 0m);
        if (!hasInvoicedQuantity && order.InvoicedTotal <= 0m)
        {
            order.InvoicedSubtotal = 0m;
            order.InvoicedDiscountAmount = 0m;
            order.InvoicedTaxAmount = 0m;
            order.InvoicedTotal = 0m;
            order.Status = order.Status == SalesOrderStatus.Cancelled
                ? SalesOrderStatus.Cancelled
                : SalesOrderStatus.Confirmed;
        }
        else
        {
            order.Status = order.Items.All(item => item.InvoicedQuantity >= item.Quantity)
                ? SalesOrderStatus.FullyInvoiced
                : SalesOrderStatus.PartiallyInvoiced;
        }

        order.LastModificationTime = now;
        order.LastModifierId = _currentUser.UserId;
        order.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        invoice.IsDeleted = true;
        invoice.DeleterId = _currentUser.UserId;
        invoice.DeletionTime = now;
        invoice.LastModificationTime = now;
        invoice.LastModifierId = _currentUser.UserId;
        invoice.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<CustomerCollectionDto?> GetCustomerCollectionAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.CustomerCollections
            .AsNoTracking()
            .Include(x => x.Allocations)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity is null)
        {
            return null;
        }

        var invoiceIds = entity.Allocations
            .Select(allocation => allocation.SalesInvoiceId)
            .Distinct()
            .ToList();

        var invoiceRows = await _db.SalesInvoices
            .AsNoTracking()
            .Where(invoice => invoiceIds.Contains(invoice.Id))
            .Select(invoice => new
            {
                invoice.Id,
                invoice.InvoiceNumber,
                invoice.SalesOrderId,
                invoice.DueDate,
                invoice.Total
            })
            .ToListAsync(cancellationToken);

        var ordersById = invoiceRows.Select(row => row.SalesOrderId)
            .Concat(entity.Allocations.Select(allocation => allocation.SalesOrderId))
            .Distinct()
            .ToList();

        var orders = await _db.SalesOrders
            .AsNoTracking()
            .Where(order => ordersById.Contains(order.Id))
            .Select(order => new { order.Id, order.OrderNumber, order.Title })
            .ToDictionaryAsync(order => order.Id, cancellationToken);

        var invoicesById = invoiceRows.ToDictionary(invoice => invoice.Id);
        var allocatedByInvoice = await GetInvoiceAllocationTotalsAsync(invoiceIds, cancellationToken);
        var preparedBy = await LoadPreparedByAsync(entity.CreatorId, cancellationToken);

        return MapCollection(entity, preparedBy, allocation =>
        {
            invoicesById.TryGetValue(allocation.SalesInvoiceId, out var invoice);
            var orderId = invoice?.SalesOrderId ?? allocation.SalesOrderId;
            orders.TryGetValue(orderId, out var order);
            var invoiceTotal = invoice?.Total ?? 0m;
            var allocatedTotal = allocatedByInvoice.GetValueOrDefault(allocation.SalesInvoiceId);

            return new CustomerCollectionAllocationDto(
                Id: allocation.Id,
                SalesInvoiceId: allocation.SalesInvoiceId,
                InvoiceNumber: invoice?.InvoiceNumber ?? allocation.InvoiceNumber,
                SalesOrderId: orderId,
                SalesOrderNumber: order?.OrderNumber ?? string.Empty,
                SalesOrderTitle: order?.Title ?? string.Empty,
                DueDate: invoice?.DueDate,
                InvoiceTotal: invoiceTotal,
                AllocatedAmount: Round(allocation.AllocatedAmount),
                InvoiceDueAmount: Math.Max(
                    0m,
                    decimal.Round(invoiceTotal - allocatedTotal, 2, MidpointRounding.AwayFromZero)));
        });
    }

    public async Task<IReadOnlyList<CustomerCollectionListDto>> GetAllCustomerCollectionsAsync(
        CancellationToken cancellationToken = default)
    {
        var rows = await _db.CustomerCollections
            .AsNoTracking()
            .OrderByDescending(x => x.CollectionDate)
            .ThenByDescending(x => x.CreationTime)
            .Select(x => new
            {
                Collection = x,
                InvoiceCount = x.Allocations.Count
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new CustomerCollectionListDto(
                Id: row.Collection.Id,
                CollectionNumber: row.Collection.CollectionNumber,
                CustomerName: row.Collection.CustomerName,
                CompanyName: row.Collection.CompanyName,
                CollectionDate: row.Collection.CollectionDate,
                Currency: row.Collection.Currency,
                PaymentMethod: row.Collection.PaymentMethod,
                Reference: row.Collection.Reference,
                Amount: row.Collection.Amount,
                InvoiceCount: row.InvoiceCount,
                Notes: row.Collection.Notes,
                CreationTime: row.Collection.CreationTime))
            .ToList();
    }

    public async Task<CustomerCollectionSummaryDto> GetCustomerCollectionSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        var collectionAggregate = await _db.CustomerCollections
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Count = group.Count(),
                Total = group.Sum(x => x.Amount)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var totalAllocated = await _db.CustomerCollectionAllocations
            .AsNoTracking()
            .SumAsync(x => (decimal?)x.AllocatedAmount, cancellationToken) ?? 0m;

        var invoiceBalances = await _db.SalesInvoices
            .AsNoTracking()
            .Select(invoice => new
            {
                invoice.Total,
                Allocated = _db.CustomerCollectionAllocations
                    .Where(allocation => allocation.SalesInvoiceId == invoice.Id)
                    .Sum(allocation => (decimal?)allocation.AllocatedAmount) ?? 0m
            })
            .ToListAsync(cancellationToken);

        var outstandingBalances = invoiceBalances
            .Select(row => Math.Max(0m, decimal.Round(row.Total - row.Allocated, 2, MidpointRounding.AwayFromZero)))
            .Where(balance => balance > 0m)
            .ToList();

        var collectionCount = collectionAggregate?.Count ?? 0;
        var totalCollected = Round(collectionAggregate?.Total ?? 0m);
        var allocated = Round(totalAllocated);
        var unallocated = Math.Max(0m, Round(totalCollected - allocated));
        var outstandingCount = outstandingBalances.Count;
        var outstandingBalance = Round(outstandingBalances.Sum());

        var insight = collectionCount == 0
            ? "Record the first customer collection and allocate one payment across multiple outstanding sales invoices."
            : $"{collectionCount} {(collectionCount == 1 ? "collection" : "collections")} totaling {Money(totalCollected)}. " +
              $"{Money(allocated)} allocated, with {outstandingCount} " +
              $"{(outstandingCount == 1 ? "invoice" : "invoices")} still carrying {Money(outstandingBalance)} outstanding.";

        return new CustomerCollectionSummaryDto(
            CollectionCount: collectionCount,
            OutstandingInvoiceCount: outstandingCount,
            TotalCollected: totalCollected,
            TotalAllocated: allocated,
            UnallocatedAmount: unallocated,
            OutstandingInvoiceBalance: outstandingBalance,
            Insight: insight);
    }

    public async Task<IReadOnlyList<CustomerCollectionInvoiceOptionDto>> GetEligibleCollectionInvoicesAsync(
        CancellationToken cancellationToken = default)
    {
        var invoices = await _db.SalesInvoices
            .AsNoTracking()
            .Where(invoice =>
                invoice.Total - (_db.CustomerCollectionAllocations
                    .Where(allocation => allocation.SalesInvoiceId == invoice.Id)
                    .Sum(allocation => (decimal?)allocation.AllocatedAmount) ?? 0m) > 0m)
            .OrderByDescending(invoice => invoice.IssueDate)
            .ThenByDescending(invoice => invoice.CreationTime)
            .Select(invoice => new
            {
                invoice.Id,
                invoice.InvoiceNumber,
                invoice.SalesOrderId,
                invoice.SalesOrderNumber,
                invoice.IssueDate,
                invoice.DueDate,
                invoice.Currency,
                invoice.IsFullInvoice,
                invoice.Total,
                Allocated = _db.CustomerCollectionAllocations
                    .Where(allocation => allocation.SalesInvoiceId == invoice.Id)
                    .Sum(allocation => (decimal?)allocation.AllocatedAmount) ?? 0m
            })
            .ToListAsync(cancellationToken);

        if (invoices.Count == 0)
        {
            return [];
        }

        var orderIds = invoices.Select(invoice => invoice.SalesOrderId).Distinct().ToList();
        var orders = await _db.SalesOrders
            .AsNoTracking()
            .Where(order => orderIds.Contains(order.Id))
            .Select(order => new
            {
                order.Id,
                order.Title,
                order.CustomerName,
                order.CompanyName,
                order.CustomerEmail,
                order.CustomerPhone,
                order.CustomerAddress
            })
            .ToDictionaryAsync(order => order.Id, cancellationToken);

        return invoices
            .Select(invoice =>
            {
                orders.TryGetValue(invoice.SalesOrderId, out var order);
                var allocated = Round(invoice.Allocated);
                var outstanding = Math.Max(0m, Round(invoice.Total - allocated));
                return new CustomerCollectionInvoiceOptionDto(
                    InvoiceId: invoice.Id,
                    InvoiceNumber: invoice.InvoiceNumber,
                    SalesOrderId: invoice.SalesOrderId,
                    SalesOrderNumber: invoice.SalesOrderNumber,
                    SalesOrderTitle: order?.Title ?? string.Empty,
                    CustomerName: order?.CustomerName ?? string.Empty,
                    CompanyName: order?.CompanyName,
                    CustomerEmail: order?.CustomerEmail,
                    CustomerPhone: order?.CustomerPhone,
                    CustomerAddress: order?.CustomerAddress,
                    IssueDate: invoice.IssueDate,
                    DueDate: invoice.DueDate,
                    Currency: invoice.Currency,
                    TypeLabel: invoice.IsFullInvoice ? "Full invoice" : "Partial invoice",
                    IsFullInvoice: invoice.IsFullInvoice,
                    InvoiceTotal: Round(invoice.Total),
                    AllocatedAmount: allocated,
                    OutstandingAmount: outstanding);
            })
            .ToList();
    }

    public async Task<CustomerCollectionsPageDto> GetCustomerCollectionsPageAsync(
        CancellationToken cancellationToken = default)
    {
        var today = _clock.UtcNow.Date;
        var summary = await GetCustomerCollectionSummaryAsync(cancellationToken);
        var eligibleInvoices = await GetEligibleCollectionInvoicesAsync(cancellationToken);

        return new CustomerCollectionsPageDto(
            Summary: summary,
            EligibleInvoices: eligibleInvoices,
            DefaultCollectionDate: today);
    }

    public async Task<CustomerCollectionDto> CreateCustomerCollectionAsync(
        CreateCustomerCollectionRequest request,
        CancellationToken cancellationToken = default)
    {
        var amount = Round(request.Amount);
        if (amount <= 0m)
        {
            throw new ValidationAppException("Collection amount must be greater than zero.");
        }

        var allocationRequests = request.Allocations ?? [];
        if (allocationRequests.Count == 0)
        {
            throw new ValidationAppException("Allocate the collection to at least one sales invoice.");
        }

        if (allocationRequests.Any(allocation => allocation.SalesInvoiceId == Guid.Empty))
        {
            throw new ValidationAppException("Choose a sales invoice to allocate this collection to.");
        }

        if (allocationRequests
                .GroupBy(allocation => allocation.SalesInvoiceId)
                .Any(group => group.Count() > 1))
        {
            throw new ValidationAppException("Each sales invoice can only be allocated once in a collection.");
        }

        var allocationTotal = Round(allocationRequests.Sum(allocation => allocation.Amount));
        if (allocationTotal != amount)
        {
            throw new ValidationAppException("Allocation total must equal the collection amount.");
        }

        var invoiceIds = allocationRequests
            .Select(allocation => allocation.SalesInvoiceId)
            .Distinct()
            .ToList();

        var invoices = await _db.SalesInvoices
            .AsNoTracking()
            .Where(invoice => invoiceIds.Contains(invoice.Id))
            .ToListAsync(cancellationToken);

        if (invoices.Count != invoiceIds.Count)
        {
            throw new ValidationAppException("Choose sales invoices from your workspace.");
        }

        var invoicesById = invoices.ToDictionary(invoice => invoice.Id);
        var existingAllocated = await GetInvoiceAllocationTotalsAsync(invoiceIds, cancellationToken);

        foreach (var allocationRequest in allocationRequests)
        {
            var allocationAmount = Round(allocationRequest.Amount);
            if (allocationAmount <= 0m)
            {
                throw new ValidationAppException("Allocation amount must be greater than zero.");
            }

            var invoice = invoicesById[allocationRequest.SalesInvoiceId];
            var outstanding = Math.Max(
                0m,
                Round(invoice.Total - existingAllocated.GetValueOrDefault(invoice.Id)));

            if (allocationAmount > outstanding)
            {
                throw new ValidationAppException(
                    $"Allocation for invoice {invoice.InvoiceNumber} cannot exceed its outstanding balance of {outstanding:0.##}.");
            }
        }

        var firstInvoice = allocationRequests[0].SalesInvoiceId == Guid.Empty
            ? invoices[0]
            : invoicesById[allocationRequests[0].SalesInvoiceId];

        if (invoices.Any(invoice =>
                !string.Equals(invoice.Currency, firstInvoice.Currency, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ValidationAppException("All allocated invoices must use the same currency.");
        }

        var orderIds = invoices.Select(invoice => invoice.SalesOrderId).Distinct().ToList();
        var orders = await _db.SalesOrders
            .AsNoTracking()
            .Where(order => orderIds.Contains(order.Id))
            .Select(order => new
            {
                order.Id,
                order.CustomerName,
                order.CompanyName,
                order.CustomerEmail,
                order.CustomerPhone,
                order.CustomerAddress
            })
            .ToDictionaryAsync(order => order.Id, cancellationToken);

        orders.TryGetValue(firstInvoice.SalesOrderId, out var firstOrder);
        var customerName = firstOrder?.CustomerName ?? string.Empty;

        if (invoices.Any(invoice =>
            {
                orders.TryGetValue(invoice.SalesOrderId, out var order);
                return !string.Equals(
                    (order?.CustomerName ?? string.Empty).Trim(),
                    customerName.Trim(),
                    StringComparison.OrdinalIgnoreCase);
            }))
        {
            throw new ValidationAppException("All allocated invoices must belong to the same customer.");
        }

        var now = _clock.UtcNow;
        var collectionDate = NormalizeDate(request.CollectionDate, now.Date);
        var collection = new CustomerCollections
        {
            TenantId = _currentUser.TenantId,
            CollectionNumber = await NextCollectionNumberAsync(collectionDate.Year, cancellationToken),
            CustomerName = customerName,
            CompanyName = firstOrder?.CompanyName,
            CustomerEmail = firstOrder?.CustomerEmail,
            CustomerPhone = firstOrder?.CustomerPhone,
            CustomerAddress = firstOrder?.CustomerAddress,
            CollectionDate = collectionDate,
            Currency = firstInvoice.Currency.Trim().ToUpperInvariant(),
            PaymentMethod = Clean(request.PaymentMethod),
            Reference = Clean(request.Reference),
            Amount = amount,
            Notes = Clean(request.Notes),
            CreationTime = now,
            CreatorId = _currentUser.UserId
        };

        collection.Allocations = allocationRequests
            .Select(allocationRequest =>
            {
                var invoice = invoicesById[allocationRequest.SalesInvoiceId];
                return new CustomerCollectionAllocations
                {
                    TenantId = collection.TenantId,
                    CustomerCollectionId = collection.Id,
                    SalesInvoiceId = invoice.Id,
                    SalesOrderId = invoice.SalesOrderId,
                    InvoiceNumber = invoice.InvoiceNumber,
                    AllocatedAmount = Round(allocationRequest.Amount),
                    CreationTime = now,
                    CreatorId = _currentUser.UserId
                };
            })
            .ToList();

        _db.CustomerCollections.Add(collection);
        await _db.SaveChangesAsync(cancellationToken);

        return await GetCustomerCollectionAsync(collection.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CustomerCollections), collection.Id);
    }

    public async Task DeleteCustomerCollectionAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var collection = await _db.CustomerCollections
            .Include(x => x.Allocations)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(CustomerCollections), id);

        var now = _clock.UtcNow;
        collection.IsDeleted = true;
        collection.DeleterId = _currentUser.UserId;
        collection.DeletionTime = now;
        collection.LastModificationTime = now;
        collection.LastModifierId = _currentUser.UserId;
        collection.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        foreach (var allocation in collection.Allocations)
        {
            allocation.IsDeleted = true;
            allocation.DeleterId = _currentUser.UserId;
            allocation.DeletionTime = now;
            allocation.LastModificationTime = now;
            allocation.LastModifierId = _currentUser.UserId;
            allocation.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<SalesDocumentFileDto> DownloadInvoicePdfAsync(
        Guid invoiceId,
        CancellationToken cancellationToken = default)
    {
        var (invoice, order, allocatedAmount) = await LoadInvoiceWithOrderAsync(invoiceId, cancellationToken);
        var preparedBy = await LoadPreparedByAsync(order.CreatorId ?? invoice.CreatorId, cancellationToken);
        var dto = MapInvoice(invoice, order, preparedBy, allocatedAmount);
        var pdf = _invoiceRenderer.Render(dto);

        return new SalesDocumentFileDto(
            FileName: $"{dto.InvoiceNumber}.pdf",
            ContentType: "application/pdf",
            Content: pdf);
    }

    public async Task<SalesDocumentSendResultDto> SendInvoiceAsync(
        Guid invoiceId,
        SendSalesDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        var (invoice, order, allocatedAmount) = await LoadInvoiceWithOrderAsync(invoiceId, cancellationToken);

        if (!Enum.TryParse<SalesDocumentChannel>(request.Channel?.Trim(), ignoreCase: true, out var channel)
            || !Enum.IsDefined(channel))
        {
            throw new ValidationAppException("Choose Email or WhatsApp as the delivery channel.");
        }

        var fallbackRecipient = channel == SalesDocumentChannel.Email
            ? order.CustomerEmail
            : order.CustomerPhone;
        var recipient = (string.IsNullOrWhiteSpace(request.Recipient) ? fallbackRecipient : request.Recipient)?.Trim();

        if (string.IsNullOrWhiteSpace(recipient))
        {
            throw new ValidationAppException(channel == SalesDocumentChannel.Email
                ? "Add a customer email address or enter a recipient email."
                : "Add a customer phone number or enter a WhatsApp number.");
        }

        if (channel == SalesDocumentChannel.Email && !EmailPattern.IsMatch(recipient))
        {
            throw new ValidationAppException("Enter a valid recipient email address.");
        }

        if (channel == SalesDocumentChannel.WhatsApp && DigitsOnly(recipient).Length < 6)
        {
            throw new ValidationAppException("Enter a valid WhatsApp number including the country code.");
        }

        var preparedBy = await LoadPreparedByAsync(order.CreatorId ?? invoice.CreatorId, cancellationToken);
        var dto = MapInvoice(invoice, order, preparedBy, allocatedAmount);
        var pdf = _invoiceRenderer.Render(dto);

        return await _invoiceDelivery.SendAsync(
            dto,
            channel,
            recipient,
            string.IsNullOrWhiteSpace(request.Message) ? null : request.Message.Trim(),
            pdf,
            cancellationToken);
    }

    private async Task<(SalesInvoices Invoice, SalesOrders Order, decimal AllocatedAmount)> LoadInvoiceWithOrderAsync(
        Guid invoiceId,
        CancellationToken cancellationToken)
    {
        var invoice = await _db.SalesInvoices
            .AsNoTracking()
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == invoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(SalesInvoices), invoiceId);

        var order = await _db.SalesOrders
            .AsNoTracking()
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == invoice.SalesOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(SalesOrders), invoice.SalesOrderId);

        var allocatedByInvoice = await GetInvoiceAllocationTotalsAsync([invoice.Id], cancellationToken);
        return (invoice, order, allocatedByInvoice.GetValueOrDefault(invoice.Id));
    }

    private async Task<string> NextOrderNumberAsync(int year, CancellationToken cancellationToken)
    {
        var prefix = $"SO-{year}-";
        var numbers = await _db.SalesOrders
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == _currentUser.TenantId && x.OrderNumber.StartsWith(prefix))
            .Select(x => x.OrderNumber)
            .ToListAsync(cancellationToken);

        return $"{prefix}{NextSequence(numbers, prefix):0000}";
    }

    private async Task<string> NextInvoiceNumberAsync(int year, CancellationToken cancellationToken)
    {
        var prefix = $"INV-{year}-";
        var numbers = await _db.SalesInvoices
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == _currentUser.TenantId && x.InvoiceNumber.StartsWith(prefix))
            .Select(x => x.InvoiceNumber)
            .ToListAsync(cancellationToken);

        return $"{prefix}{NextSequence(numbers, prefix):0000}";
    }

    private async Task<string> NextCollectionNumberAsync(int year, CancellationToken cancellationToken)
    {
        var prefix = $"COL-{year}-";
        var numbers = await _db.CustomerCollections
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == _currentUser.TenantId && x.CollectionNumber.StartsWith(prefix))
            .Select(x => x.CollectionNumber)
            .ToListAsync(cancellationToken);

        return $"{prefix}{NextSequence(numbers, prefix):0000}";
    }

    private static int NextSequence(IEnumerable<string> numbers, string prefix)
    {
        var next = 1;
        foreach (var number in numbers)
        {
            if (number.Length > prefix.Length &&
                int.TryParse(number[prefix.Length..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) &&
                parsed >= next)
            {
                next = parsed + 1;
            }
        }

        return next;
    }

    private async Task<CrmSalesDocuments?> LoadQuotationAsync(
        Guid? quotationId,
        CancellationToken cancellationToken)
    {
        if (quotationId is null)
        {
            return null;
        }

        var quotation = await _db.CrmSalesDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == quotationId.Value && x.DocumentType == SalesDocumentType.Quotation,
                cancellationToken);

        return quotation ?? throw new ValidationAppException("Choose a quotation from your workspace.");
    }

    private async Task EnsureLeadExistsAsync(Guid? leadId, CancellationToken cancellationToken)
    {
        if (leadId is null)
        {
            return;
        }

        var exists = await _db.CrmLeads
            .AsNoTracking()
            .AnyAsync(x => x.Id == leadId.Value, cancellationToken);

        if (!exists)
        {
            throw new ValidationAppException("Choose a lead from your workspace.");
        }
    }

    private async Task<string> LoadPreparedByAsync(Guid? userId, CancellationToken cancellationToken)
    {
        if (userId is null)
        {
            return "Sales team";
        }

        var user = await _db.Users
            .AsNoTracking()
            .Where(x => x.Id == userId.Value)
            .Select(x => new { x.DisplayName, x.Email })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return "Sales team";
        }

        return string.IsNullOrWhiteSpace(user.DisplayName) ? user.Email : user.DisplayName;
    }

    private static void ApplyFields(SalesOrders entity, SalesOrderRequest request, DateTime issueDate)
    {
        entity.Title = request.Title.Trim();
        entity.LeadId = request.LeadId;
        entity.CustomerName = request.CustomerName.Trim();
        entity.CompanyName = Clean(request.CompanyName);
        entity.CustomerEmail = Clean(request.CustomerEmail);
        entity.CustomerPhone = Clean(request.CustomerPhone);
        entity.CustomerAddress = Clean(request.CustomerAddress);
        entity.IssueDate = issueDate;
        entity.DeliveryDate = request.DeliveryDate?.Date;
        entity.Currency = request.Currency.Trim().ToUpperInvariant();
        entity.Notes = Clean(request.Notes);
        entity.Terms = Clean(request.Terms);
    }

    private static List<SalesOrderItems> BuildItems(
        SalesOrders entity,
        SalesOrderRequest request,
        DateTime now)
    {
        var items = new List<SalesOrderItems>();
        var position = 1;

        foreach (var requestItem in request.Items)
        {
            var quantity = decimal.Round(requestItem.Quantity, 2, MidpointRounding.AwayFromZero);
            var unitPrice = decimal.Round(requestItem.UnitPrice, 2, MidpointRounding.AwayFromZero);
            items.Add(new SalesOrderItems
            {
                TenantId = entity.TenantId,
                SalesOrderId = entity.Id,
                Position = position++,
                Description = requestItem.Description.Trim(),
                Quantity = quantity,
                UnitPrice = unitPrice,
                LineTotal = decimal.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero),
                InvoicedQuantity = 0m,
                InvoicedAmount = 0m,
                CreationTime = now,
                CreatorId = entity.CreatorId ?? entity.LastModifierId
            });
        }

        return items;
    }

    private static void ApplyTotals(
        SalesOrders entity,
        IReadOnlyList<SalesOrderItems> items,
        SalesOrderRequest request)
    {
        var subtotal = decimal.Round(items.Sum(item => item.LineTotal), 2, MidpointRounding.AwayFromZero);
        var requestedDiscount = decimal.Round(Math.Max(0m, request.DiscountAmount), 2, MidpointRounding.AwayFromZero);
        var discount = Math.Min(requestedDiscount, subtotal);
        var taxPercent = decimal.Round(Math.Clamp(request.TaxPercent, 0m, 100m), 2, MidpointRounding.AwayFromZero);
        var taxable = subtotal - discount;
        var tax = decimal.Round(taxable * taxPercent / 100m, 2, MidpointRounding.AwayFromZero);

        entity.Subtotal = subtotal;
        entity.DiscountAmount = discount;
        entity.TaxPercent = taxPercent;
        entity.TaxAmount = tax;
        entity.Total = decimal.Round(taxable + tax, 2, MidpointRounding.AwayFromZero);
    }

    private static SalesOrderSummaryDto BuildSummary(SalesOrderSummaryAggregate summary)
    {
        var totalValue = Round(summary.TotalValue);
        var invoicedValue = Round(summary.InvoicedValue);
        var remainingValue = Math.Max(0m, totalValue - invoicedValue);

        var insight = summary.Count == 0
            ? "Create the first sales order from an accepted quotation, then invoice it once or in stages."
            : $"{summary.Count} {(summary.Count == 1 ? "sales order" : "sales orders")} worth {Money(totalValue)}. " +
              $"{Money(invoicedValue)} invoiced across {summary.FullyInvoiced} closed and {summary.PartiallyInvoiced} partial " +
              $"{(summary.PartiallyInvoiced == 1 ? "order" : "orders")}, with {Money(remainingValue)} left to bill.";

        return new SalesOrderSummaryDto(
            OrderCount: summary.Count,
            DraftCount: summary.Draft,
            ConfirmedCount: summary.Confirmed,
            PartiallyInvoicedCount: summary.PartiallyInvoiced,
            FullyInvoicedCount: summary.FullyInvoiced,
            CancelledCount: summary.Cancelled,
            TotalValue: totalValue,
            InvoicedValue: invoicedValue,
            RemainingValue: remainingValue,
            Insight: insight);
    }

    private sealed record SalesOrderSummaryAggregate(
        int Count,
        int Draft,
        int Confirmed,
        int PartiallyInvoiced,
        int FullyInvoiced,
        int Cancelled,
        decimal TotalValue,
        decimal InvoicedValue)
    {
        public static SalesOrderSummaryAggregate Empty { get; } =
            new(0, 0, 0, 0, 0, 0, 0m, 0m);
    }

    private static SalesOrderListDto MapList(SalesOrders entity, int invoiceCount, int dueInvoiceCount) => new(
        Id: entity.Id,
        OrderNumber: entity.OrderNumber,
        Title: entity.Title,
        QuotationId: entity.QuotationId,
        QuotationNumber: entity.QuotationNumber,
        CustomerName: entity.CustomerName,
        CompanyName: entity.CompanyName,
        Status: entity.Status,
        StatusLabel: entity.Status.ToLabel(),
        StatusTone: entity.Status.ToTone(),
        IssueDate: entity.IssueDate,
        DeliveryDate: entity.DeliveryDate,
        Currency: entity.Currency,
        Subtotal: entity.Subtotal,
        Total: entity.Total,
        InvoicedTotal: entity.InvoicedTotal,
        RemainingAmount: Math.Max(0m, decimal.Round(entity.Total - entity.InvoicedTotal, 2, MidpointRounding.AwayFromZero)),
        InvoiceCount: invoiceCount,
        DueInvoiceCount: dueInvoiceCount,
        CreationTime: entity.CreationTime);

    private static SalesOrderDto Map(
        SalesOrders entity,
        string preparedBy,
        IReadOnlyDictionary<Guid, decimal>? allocatedByInvoice = null)
    {
        var allocations = allocatedByInvoice ?? new Dictionary<Guid, decimal>();
        var dueInvoiceCount = entity.Invoices.Count(invoice =>
            decimal.Round(invoice.Total - allocations.GetValueOrDefault(invoice.Id), 2, MidpointRounding.AwayFromZero) > 0m);

        return new SalesOrderDto(
            Id: entity.Id,
            OrderNumber: entity.OrderNumber,
            Title: entity.Title,
            QuotationId: entity.QuotationId,
            QuotationNumber: entity.QuotationNumber,
            Status: entity.Status,
            StatusLabel: entity.Status.ToLabel(),
            StatusTone: entity.Status.ToTone(),
            LeadId: entity.LeadId,
            CustomerName: entity.CustomerName,
            CompanyName: entity.CompanyName,
            CustomerEmail: entity.CustomerEmail,
            CustomerPhone: entity.CustomerPhone,
            CustomerAddress: entity.CustomerAddress,
            IssueDate: entity.IssueDate,
            DeliveryDate: entity.DeliveryDate,
            Currency: entity.Currency,
            Notes: entity.Notes,
            Terms: entity.Terms,
            Subtotal: entity.Subtotal,
            DiscountAmount: entity.DiscountAmount,
            TaxPercent: entity.TaxPercent,
            TaxAmount: entity.TaxAmount,
            Total: entity.Total,
            InvoicedSubtotal: entity.InvoicedSubtotal,
            InvoicedDiscountAmount: entity.InvoicedDiscountAmount,
            InvoicedTaxAmount: entity.InvoicedTaxAmount,
            InvoicedTotal: entity.InvoicedTotal,
            DueInvoiceCount: dueInvoiceCount,
            RemainingAmount: Math.Max(0m, decimal.Round(entity.Total - entity.InvoicedTotal, 2, MidpointRounding.AwayFromZero)),
            PreparedBy: preparedBy,
            CreationTime: entity.CreationTime,
            Items: entity.Items
                .OrderBy(item => item.Position)
                .Select(item => new SalesOrderItemDto(
                    Id: item.Id,
                    Position: item.Position,
                    Description: item.Description,
                    Quantity: item.Quantity,
                    UnitPrice: item.UnitPrice,
                    LineTotal: item.LineTotal,
                    InvoicedQuantity: item.InvoicedQuantity,
                    RemainingQuantity: Math.Max(
                        0m,
                        decimal.Round(item.Quantity - item.InvoicedQuantity, 2, MidpointRounding.AwayFromZero))))
                .ToList(),
            Invoices: entity.Invoices
                .OrderByDescending(invoice => invoice.IssueDate)
                .ThenByDescending(invoice => invoice.CreationTime)
                .Select(invoice => MapInvoice(
                    invoice,
                    entity,
                    preparedBy,
                    allocations.GetValueOrDefault(invoice.Id)))
                .ToList());
    }

    private static CustomerCollectionDto MapCollection(
        CustomerCollections entity,
        string preparedBy,
        Func<CustomerCollectionAllocations, CustomerCollectionAllocationDto> mapAllocation) => new(
            Id: entity.Id,
            CollectionNumber: entity.CollectionNumber,
            CustomerName: entity.CustomerName,
            CompanyName: entity.CompanyName,
            CustomerEmail: entity.CustomerEmail,
            CustomerPhone: entity.CustomerPhone,
            CustomerAddress: entity.CustomerAddress,
            CollectionDate: entity.CollectionDate,
            Currency: entity.Currency,
            PaymentMethod: entity.PaymentMethod,
            Reference: entity.Reference,
            Amount: entity.Amount,
            Notes: entity.Notes,
            PreparedBy: preparedBy,
            CreationTime: entity.CreationTime,
            Allocations: entity.Allocations
                .OrderBy(allocation => allocation.CreationTime)
                .Select(mapAllocation)
                .ToList());

    private static SalesInvoiceDto MapInvoice(
        SalesInvoices invoice,
        SalesOrders? order,
        string preparedBy,
        decimal allocatedAmount)
    {
        var allocated = Math.Max(0m, decimal.Round(allocatedAmount, 2, MidpointRounding.AwayFromZero));

        // Partial invoices carry the remaining unbilled services and the
        // outstanding invoice balance so customers can see what is still due.
        IReadOnlyList<SalesInvoiceDueServiceDto> dueServices = invoice.IsFullInvoice || order?.Items is null
            ? []
            : order.Items
                .Select(item => new
                {
                    Item = item,
                    RemainingQuantity = Math.Max(
                        0m,
                        decimal.Round(item.Quantity - item.InvoicedQuantity, 2, MidpointRounding.AwayFromZero))
                })
                .Where(x => x.RemainingQuantity > 0m)
                .OrderBy(x => x.Item.Position)
                .Select(x => new SalesInvoiceDueServiceDto(
                    SalesOrderItemId: x.Item.Id,
                    Position: x.Item.Position,
                    Description: x.Item.Description,
                    RemainingQuantity: x.RemainingQuantity,
                    UnitPrice: x.Item.UnitPrice,
                    Amount: decimal.Round(x.RemainingQuantity * x.Item.UnitPrice, 2, MidpointRounding.AwayFromZero)))
                .ToList();

        var dueAmount = invoice.IsFullInvoice || order is null
            ? 0m
            : Math.Max(
                0m,
                decimal.Round(order.Total - order.InvoicedTotal - allocated, 2, MidpointRounding.AwayFromZero));

        return new SalesInvoiceDto(
            Id: invoice.Id,
            SalesOrderId: invoice.SalesOrderId,
            SalesOrderNumber: invoice.SalesOrderNumber,
            SalesOrderTitle: order?.Title ?? string.Empty,
            InvoiceNumber: invoice.InvoiceNumber,
            CustomerName: order?.CustomerName ?? string.Empty,
            CompanyName: order?.CompanyName,
            CustomerEmail: order?.CustomerEmail,
            CustomerPhone: order?.CustomerPhone,
            CustomerAddress: order?.CustomerAddress,
            IssueDate: invoice.IssueDate,
            DueDate: invoice.DueDate,
            Currency: invoice.Currency,
            Notes: invoice.Notes,
            IsFullInvoice: invoice.IsFullInvoice,
            TypeLabel: invoice.IsFullInvoice ? "Full invoice" : "Partial invoice",
            Subtotal: invoice.Subtotal,
            DiscountAmount: invoice.DiscountAmount,
            TaxPercent: invoice.TaxPercent,
            TaxAmount: invoice.TaxAmount,
            Total: invoice.Total,
            AllocatedAmount: allocated,
            DueAmount: dueAmount,
            PreparedBy: preparedBy,
            CreationTime: invoice.CreationTime,
            DueServices: dueServices,
            Items: invoice.Items
                .OrderBy(item => item.Position)
                .Select(item => new SalesInvoiceItemDto(
                    Id: item.Id,
                    SalesOrderItemId: item.SalesOrderItemId,
                    Position: item.Position,
                    Description: item.Description,
                    Quantity: item.Quantity,
                    UnitPrice: item.UnitPrice,
                    LineTotal: item.LineTotal))
                .ToList());
    }

    private static SalesInvoiceListDto MapInvoiceList(
        SalesInvoices invoice,
        int itemCount,
        string orderTitle,
        string customerName,
        string? companyName,
        string? customerEmail,
        string? customerPhone,
        decimal allocatedAmount)
    {
        var allocated = Math.Max(0m, decimal.Round(allocatedAmount, 2, MidpointRounding.AwayFromZero));
        return new SalesInvoiceListDto(
            Id: invoice.Id,
            InvoiceNumber: invoice.InvoiceNumber,
            SalesOrderId: invoice.SalesOrderId,
            SalesOrderNumber: invoice.SalesOrderNumber,
            SalesOrderTitle: orderTitle,
            CustomerName: customerName,
            CompanyName: companyName,
            CustomerEmail: customerEmail,
            CustomerPhone: customerPhone,
            IssueDate: invoice.IssueDate,
            DueDate: invoice.DueDate,
            Currency: invoice.Currency,
            IsFullInvoice: invoice.IsFullInvoice,
            TypeLabel: invoice.IsFullInvoice ? "Full invoice" : "Partial invoice",
            Subtotal: invoice.Subtotal,
            DiscountAmount: invoice.DiscountAmount,
            TaxPercent: invoice.TaxPercent,
            TaxAmount: invoice.TaxAmount,
            Total: invoice.Total,
            AllocatedAmount: allocated,
            DueAmount: Math.Max(
                0m,
                decimal.Round(invoice.Total - allocated, 2, MidpointRounding.AwayFromZero)),
            ItemCount: itemCount,
            CreationTime: invoice.CreationTime);
    }

    private async Task<Dictionary<Guid, decimal>> GetInvoiceAllocationTotalsAsync(
        IEnumerable<Guid> invoiceIds,
        CancellationToken cancellationToken)
    {
        var ids = invoiceIds
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (ids.Count == 0)
        {
            return [];
        }

        return await _db.CustomerCollectionAllocations
            .AsNoTracking()
            .Where(x => ids.Contains(x.SalesInvoiceId))
            .GroupBy(x => x.SalesInvoiceId)
            .Select(group => new
            {
                InvoiceId = group.Key,
                AllocatedAmount = group.Sum(x => x.AllocatedAmount)
            })
            .ToDictionaryAsync(
                row => row.InvoiceId,
                row => row.AllocatedAmount,
                cancellationToken);
    }

    private static SalesInvoiceSummaryDto BuildInvoiceSummary(SalesInvoiceSummaryAggregate summary)
    {
        var count = summary.Count;
        var fullCount = summary.FullCount;
        var partialCount = count - fullCount;
        var total = Round(summary.Total);
        var fullValue = Round(summary.FullValue);
        var partialValue = Round(summary.PartialValue);
        var tax = Round(summary.Tax);
        var discount = Round(summary.Discount);

        var insight = count == 0
            ? "Raise the first invoice from an eligible sales order. Invoice partially for milestones or in full to close the order."
            : $"{count} {(count == 1 ? "invoice" : "invoices")} worth {Money(total)}. " +
              $"{fullCount} full {(fullCount == 1 ? "invoice closes" : "invoices close")} an order, while {partialCount} partial " +
              $"{(partialCount == 1 ? "invoice" : "invoices")} track staged billing.";

        return new SalesInvoiceSummaryDto(
            InvoiceCount: count,
            PartialInvoiceCount: partialCount,
            FullInvoiceCount: fullCount,
            TotalInvoiced: total,
            FullInvoiceValue: fullValue,
            PartialInvoiceValue: partialValue,
            TotalTax: tax,
            TotalDiscount: discount,
            Insight: insight);
    }

    private sealed record SalesInvoiceSummaryAggregate(
        int Count,
        int FullCount,
        decimal Total,
        decimal FullValue,
        decimal PartialValue,
        decimal Tax,
        decimal Discount)
    {
        public static SalesInvoiceSummaryAggregate Empty { get; } =
            new(0, 0, 0m, 0m, 0m, 0m, 0m);
    }

    private static string DigitsOnly(string value) =>
        new(value.Where(char.IsDigit).ToArray());

    private static decimal Round(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private static DateTime NormalizeDate(DateTime value, DateTime fallback) =>
        value == default ? fallback : value.Date;

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Money(decimal value) =>
        "$" + value.ToString("N0", CultureInfo.InvariantCulture);
}
