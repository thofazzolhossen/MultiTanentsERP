using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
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
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public SalesOrdersService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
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
        var orders = await _db.SalesOrders
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return BuildSummary(orders);
    }

    public async Task<IReadOnlyList<SalesOrderListDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var orders = await _db.SalesOrders
            .AsNoTracking()
            .Include(x => x.Invoices)
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        return orders.Select(MapList).ToList();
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

        var preparedBy = await LoadPreparedByAsync(entity.CreatorId, cancellationToken);
        return Map(entity, preparedBy);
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
            .FirstOrDefaultAsync(x => x.Id == invoice.SalesOrderId, cancellationToken);

        return MapInvoice(invoice, order);
    }

    public async Task<IReadOnlyList<SalesInvoiceListDto>> GetAllInvoicesAsync(
        CancellationToken cancellationToken = default)
    {
        var invoices = await _db.SalesInvoices
            .AsNoTracking()
            .Include(x => x.Items)
            .OrderByDescending(x => x.IssueDate)
            .ThenByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        if (invoices.Count == 0)
        {
            return [];
        }

        var orderIds = invoices
            .Select(x => x.SalesOrderId)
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
                x.CompanyName
            })
            .ToListAsync(cancellationToken);

        var orders = orderRows.ToDictionary(x => x.Id);

        return invoices
            .Select(invoice =>
            {
                orders.TryGetValue(invoice.SalesOrderId, out var order);
                return MapInvoiceList(
                    invoice,
                    order?.Title ?? string.Empty,
                    order?.CustomerName ?? string.Empty,
                    order?.CompanyName);
            })
            .ToList();
    }

    public async Task<SalesInvoiceSummaryDto> GetInvoiceSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        var invoices = await _db.SalesInvoices
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return BuildInvoiceSummary(invoices);
    }

    public async Task<IReadOnlyList<SalesInvoiceOrderOptionDto>> GetEligibleInvoiceOrdersAsync(
        CancellationToken cancellationToken = default)
    {
        var orders = await _db.SalesOrders
            .AsNoTracking()
            .Include(x => x.Items)
            .Where(x => x.Status != SalesOrderStatus.Cancelled)
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        return orders
            .Where(order => order.Items.Any(item => RemainingQuantity(item) > 0m))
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
                RemainingLineCount: order.Items.Count(item => RemainingQuantity(item) > 0m)))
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
        return MapInvoice(invoice, order);
    }

    public async Task DeleteInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var invoice = await _db.SalesInvoices
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == invoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(SalesInvoices), invoiceId);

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

    private static SalesOrderSummaryDto BuildSummary(IReadOnlyList<SalesOrders> orders)
    {
        var count = orders.Count;
        var draft = orders.Count(x => x.Status == SalesOrderStatus.Draft);
        var confirmed = orders.Count(x => x.Status == SalesOrderStatus.Confirmed);
        var partiallyInvoiced = orders.Count(x => x.Status == SalesOrderStatus.PartiallyInvoiced);
        var fullyInvoiced = orders.Count(x => x.Status == SalesOrderStatus.FullyInvoiced);
        var cancelled = orders.Count(x => x.Status == SalesOrderStatus.Cancelled);

        var activeOrders = orders.Where(x => x.Status != SalesOrderStatus.Cancelled).ToList();
        var totalValue = activeOrders.Sum(x => x.Total);
        var invoicedValue = activeOrders.Sum(x => x.InvoicedTotal);
        var remainingValue = Math.Max(0m, totalValue - invoicedValue);

        var insight = count == 0
            ? "Create the first sales order from an accepted quotation, then invoice it once or in stages."
            : $"{count} {(count == 1 ? "sales order" : "sales orders")} worth {Money(totalValue)}. " +
              $"{Money(invoicedValue)} invoiced across {fullyInvoiced} closed and {partiallyInvoiced} partial " +
              $"{(partiallyInvoiced == 1 ? "order" : "orders")}, with {Money(remainingValue)} left to bill.";

        return new SalesOrderSummaryDto(
            OrderCount: count,
            DraftCount: draft,
            ConfirmedCount: confirmed,
            PartiallyInvoicedCount: partiallyInvoiced,
            FullyInvoicedCount: fullyInvoiced,
            CancelledCount: cancelled,
            TotalValue: totalValue,
            InvoicedValue: invoicedValue,
            RemainingValue: remainingValue,
            Insight: insight);
    }

    private static SalesOrderListDto MapList(SalesOrders entity) => new(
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
        InvoiceCount: entity.Invoices.Count,
        CreationTime: entity.CreationTime);

    private static SalesOrderDto Map(SalesOrders entity, string preparedBy) => new(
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
            .Select(invoice => MapInvoice(invoice, entity))
            .ToList());

    private static SalesInvoiceDto MapInvoice(SalesInvoices invoice, SalesOrders? order = null) => new(
        Id: invoice.Id,
        SalesOrderId: invoice.SalesOrderId,
        SalesOrderNumber: invoice.SalesOrderNumber,
        SalesOrderTitle: order?.Title ?? string.Empty,
        InvoiceNumber: invoice.InvoiceNumber,
        CustomerName: order?.CustomerName ?? string.Empty,
        CompanyName: order?.CompanyName,
        CustomerEmail: order?.CustomerEmail,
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
        CreationTime: invoice.CreationTime,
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

    private static SalesInvoiceListDto MapInvoiceList(
        SalesInvoices invoice,
        string orderTitle,
        string customerName,
        string? companyName) => new(
            Id: invoice.Id,
            InvoiceNumber: invoice.InvoiceNumber,
            SalesOrderId: invoice.SalesOrderId,
            SalesOrderNumber: invoice.SalesOrderNumber,
            SalesOrderTitle: orderTitle,
            CustomerName: customerName,
            CompanyName: companyName,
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
            ItemCount: invoice.Items.Count,
            CreationTime: invoice.CreationTime);

    private static SalesInvoiceSummaryDto BuildInvoiceSummary(IReadOnlyList<SalesInvoices> invoices)
    {
        var count = invoices.Count;
        var fullCount = invoices.Count(x => x.IsFullInvoice);
        var partialCount = count - fullCount;
        var total = Round(invoices.Sum(x => x.Total));
        var fullValue = Round(invoices.Where(x => x.IsFullInvoice).Sum(x => x.Total));
        var partialValue = Round(invoices.Where(x => !x.IsFullInvoice).Sum(x => x.Total));
        var tax = Round(invoices.Sum(x => x.TaxAmount));
        var discount = Round(invoices.Sum(x => x.DiscountAmount));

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

    private static decimal RemainingQuantity(SalesOrderItems item) =>
        Math.Max(
            0m,
            decimal.Round(item.Quantity - item.InvoicedQuantity, 2, MidpointRounding.AwayFromZero));

    private static decimal Round(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private static DateTime NormalizeDate(DateTime value, DateTime fallback) =>
        value == default ? fallback : value.Date;

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Money(decimal value) =>
        "$" + value.ToString("N0", CultureInfo.InvariantCulture);
}
