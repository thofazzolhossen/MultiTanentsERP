using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Application.Sales;
using MultiTERP.Domain.CRM.Entities;
using MultiTERP.Shared.Enums;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class SalesOrdersServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Creates_multiple_orders_from_one_quotation_and_soft_deletes_them()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        harness.AddTenant(tenantId, "acme");
        harness.AddUser(userId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");

        var user = await harness.Db.Users.FindAsync(userId);
        user!.DisplayName = "Order Taker";

        var service = new SalesOrdersService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(Now),
            new FakeInvoiceRenderer(),
            new FakeInvoiceDeliveryService());

        var quotation = await AddQuotationAsync(harness, tenantId, userId, "QUOT-2026-0001");

        harness.Db.Services.Add(new CrmServices
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Implementation",
            Description = "Rollout services",
            IsActive = true
        });
        await harness.Db.SaveChangesAsync();

        var first = await service.CreateAsync(Request(
            title: "Phase 1 order",
            quotationId: quotation.Id,
            discount: 150m,
            taxPercent: 10m,
            status: SalesOrderStatus.Confirmed));

        Assert.Equal("SO-2026-0001", first.OrderNumber);
        Assert.Equal(quotation.Id, first.QuotationId);
        Assert.Equal("QUOT-2026-0001", first.QuotationNumber);
        Assert.Equal("Confirmed", first.StatusLabel);
        Assert.Equal("Order Taker", first.PreparedBy);
        Assert.Equal(2500m, first.Subtotal);
        Assert.Equal(150m, first.DiscountAmount);
        Assert.Equal(235m, first.TaxAmount);
        Assert.Equal(2585m, first.Total);
        Assert.Equal(2585m, first.RemainingAmount);
        Assert.Equal(0m, first.InvoicedTotal);
        Assert.Collection(
            first.Items,
            item =>
            {
                Assert.Equal(1, item.Position);
                Assert.Equal("Implementation", item.Description);
                Assert.Equal(2m, item.Quantity);
                Assert.Equal(2000m, item.LineTotal);
                Assert.Equal(2m, item.RemainingQuantity);
            },
            item =>
            {
                Assert.Equal(2, item.Position);
                Assert.Equal("Training", item.Description);
                Assert.Equal(500m, item.LineTotal);
            });

        var second = await service.CreateAsync(Request(
            title: "Phase 2 order",
            quotationId: quotation.Id,
            discount: 0m,
            taxPercent: 0m,
            quantity: 1m,
            unitPrice: 1000m,
            includeTraining: false));

        Assert.Equal("SO-2026-0002", second.OrderNumber);
        Assert.Equal(quotation.Id, second.QuotationId);
        Assert.Equal(1000m, second.Total);
        Assert.Equal("Draft", second.StatusLabel);

        var page = await service.GetPageAsync();
        Assert.Equal(2, page.Summary.OrderCount);
        Assert.Equal(1, page.Summary.DraftCount);
        Assert.Equal(1, page.Summary.ConfirmedCount);
        Assert.Equal(3585m, page.Summary.TotalValue);
        Assert.Equal(0m, page.Summary.InvoicedValue);
        Assert.Equal(3585m, page.Summary.RemainingValue);
        Assert.Contains("2 sales orders", page.Summary.Insight);
        Assert.Contains(page.Services, item => item.Name == "Implementation");

        var quotationOption = Assert.Single(page.Quotations);
        Assert.Equal(2, quotationOption.OrderCount);
        Assert.Equal(2, quotationOption.Items.Count);

        await service.UpdateAsync(first.Id, Request(
            title: "Revised phase 1",
            quotationId: quotation.Id,
            discount: 100m,
            taxPercent: 5m,
            quantity: 1m,
            unitPrice: 1000m,
            status: SalesOrderStatus.Confirmed));

        var updated = await service.GetAsync(first.Id);
        Assert.NotNull(updated);
        Assert.Equal("Revised phase 1", updated!.Title);
        Assert.Equal(1500m, updated.Subtotal);
        Assert.Equal(100m, updated.DiscountAmount);
        Assert.Equal(70m, updated.TaxAmount);
        Assert.Equal(1470m, updated.Total);
        Assert.Equal(2, updated.Items.Count);

        await service.DeleteAsync(first.Id);

        Assert.Null(await service.GetAsync(first.Id));
        var deletedItems = await harness.Db.SalesOrderItems
            .IgnoreQueryFilters()
            .Where(item => item.SalesOrderId == first.Id)
            .ToListAsync();
        Assert.Equal(2, deletedItems.Count);
        Assert.All(deletedItems, item => Assert.True(item.IsDeleted));
        Assert.Single(await service.GetAllAsync());
        Assert.Null(await service.GetAsync(first.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(first.Id));
    }

    [Fact]
    public async Task Partial_and_full_invoices_track_balances_and_close_the_order()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        harness.AddTenant(tenantId, "acme");
        harness.AddUser(userId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new SalesOrdersService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(Now),
            new FakeInvoiceRenderer(),
            new FakeInvoiceDeliveryService());

        var order = await service.CreateAsync(new SalesOrderRequest
        {
            Title = "Billable rollout",
            CustomerName = "Acme Buyer",
            CompanyName = "Contoso",
            IssueDate = Now.Date,
            DeliveryDate = Now.Date.AddDays(7),
            Currency = "usd",
            DiscountAmount = 50m,
            TaxPercent = 10m,
            Status = SalesOrderStatus.Confirmed,
            Items =
            [
                new SalesOrderItemRequest
                {
                    Description = "Implementation",
                    Quantity = 4m,
                    UnitPrice = 100m
                },
                new SalesOrderItemRequest
                {
                    Description = "Training",
                    Quantity = 2m,
                    UnitPrice = 50m
                }
            ]
        });

        Assert.Equal("USD", order.Currency);
        Assert.Equal(500m, order.Subtotal);
        Assert.Equal(50m, order.DiscountAmount);
        Assert.Equal(45m, order.TaxAmount);
        Assert.Equal(495m, order.Total);
        var implementationId = order.Items[0].Id;
        var trainingId = order.Items[1].Id;

        var firstInvoice = await service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Partial",
            IssueDate = Now.Date,
            DueDate = Now.Date.AddDays(14),
            Notes = "Milestone 1",
            Items =
            [
                new SalesInvoiceLineRequest { SalesOrderItemId = implementationId, Quantity = 1m },
                new SalesInvoiceLineRequest { SalesOrderItemId = trainingId, Quantity = 1m }
            ]
        });

        Assert.Equal("INV-2026-0001", firstInvoice.InvoiceNumber);
        Assert.False(firstInvoice.IsFullInvoice);
        Assert.Equal("Partial invoice", firstInvoice.TypeLabel);
        Assert.Equal(150m, firstInvoice.Subtotal);
        Assert.Equal(15m, firstInvoice.DiscountAmount);
        Assert.Equal(13.5m, firstInvoice.TaxAmount);
        Assert.Equal(148.5m, firstInvoice.Total);
        Assert.Equal(2, firstInvoice.Items.Count);

        var afterFirst = await service.GetAsync(order.Id);
        Assert.NotNull(afterFirst);
        Assert.Equal(SalesOrderStatus.PartiallyInvoiced, afterFirst!.Status);
        Assert.Equal("Partially invoiced", afterFirst.StatusLabel);
        Assert.Equal(148.5m, afterFirst.InvoicedTotal);
        Assert.Equal(346.5m, afterFirst.RemainingAmount);
        Assert.Equal(1m, afterFirst.Items[0].InvoicedQuantity);
        Assert.Equal(3m, afterFirst.Items[0].RemainingQuantity);
        Assert.Equal(1m, afterFirst.Items[1].InvoicedQuantity);
        Assert.Equal(1m, afterFirst.Items[1].RemainingQuantity);
        Assert.Single(afterFirst.Invoices);

        await Assert.ThrowsAsync<ValidationAppException>(() => service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Partial",
            IssueDate = Now.Date,
            Items =
            [
                new SalesInvoiceLineRequest { SalesOrderItemId = implementationId, Quantity = 4m }
            ]
        }));

        var secondInvoice = await service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Partial",
            IssueDate = Now.Date.AddDays(1),
            Items =
            [
                new SalesInvoiceLineRequest { SalesOrderItemId = implementationId, Quantity = 1m }
            ]
        });

        Assert.Equal("INV-2026-0002", secondInvoice.InvoiceNumber);
        Assert.False(secondInvoice.IsFullInvoice);
        Assert.Equal(100m, secondInvoice.Subtotal);
        Assert.Equal(10m, secondInvoice.DiscountAmount);
        Assert.Equal(9m, secondInvoice.TaxAmount);
        Assert.Equal(99m, secondInvoice.Total);

        var afterSecond = await service.GetAsync(order.Id);
        Assert.Equal(247.5m, afterSecond!.InvoicedTotal);
        Assert.Equal(247.5m, afterSecond.RemainingAmount);
        Assert.Equal(SalesOrderStatus.PartiallyInvoiced, afterSecond.Status);

        var fullInvoice = await service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Full",
            IssueDate = Now.Date.AddDays(2)
        });

        Assert.Equal("INV-2026-0003", fullInvoice.InvoiceNumber);
        Assert.True(fullInvoice.IsFullInvoice);
        Assert.Equal("Full invoice", fullInvoice.TypeLabel);
        Assert.Equal(250m, fullInvoice.Subtotal);
        Assert.Equal(25m, fullInvoice.DiscountAmount);
        Assert.Equal(22.5m, fullInvoice.TaxAmount);
        Assert.Equal(247.5m, fullInvoice.Total);
        Assert.Equal(2, fullInvoice.Items.Count);
        Assert.Equal(2m, fullInvoice.Items[0].Quantity);
        Assert.Equal(1m, fullInvoice.Items[1].Quantity);

        var closed = await service.GetAsync(order.Id);
        Assert.NotNull(closed);
        Assert.Equal(SalesOrderStatus.FullyInvoiced, closed!.Status);
        Assert.Equal("Fully invoiced", closed.StatusLabel);
        Assert.Equal(495m, closed.InvoicedTotal);
        Assert.Equal(0m, closed.RemainingAmount);
        Assert.Equal(500m, closed.InvoicedSubtotal);
        Assert.Equal(50m, closed.InvoicedDiscountAmount);
        Assert.Equal(45m, closed.InvoicedTaxAmount);
        Assert.All(closed.Items, item => Assert.Equal(0m, item.RemainingQuantity));
        Assert.Equal(3, closed.Invoices.Count);

        await Assert.ThrowsAsync<ValidationAppException>(() => service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Full",
            IssueDate = Now.Date.AddDays(3)
        }));
        await Assert.ThrowsAsync<ValidationAppException>(() => service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Partial",
            IssueDate = Now.Date.AddDays(3),
            Items =
            [
                new SalesInvoiceLineRequest { SalesOrderItemId = implementationId, Quantity = 1m }
            ]
        }));
        await Assert.ThrowsAsync<ValidationAppException>(() => service.UpdateAsync(order.Id, Request("Locked", 0m, 0m)));
        await Assert.ThrowsAsync<ValidationAppException>(() => service.DeleteAsync(order.Id));

        var summary = await service.GetSummaryAsync();
        Assert.Equal(1, summary.FullyInvoicedCount);
        Assert.Equal(495m, summary.InvoicedValue);
        Assert.Equal(0m, summary.RemainingValue);

        var loadedInvoice = await service.GetInvoiceAsync(fullInvoice.Id);
        Assert.NotNull(loadedInvoice);
        Assert.Equal("INV-2026-0003", loadedInvoice!.InvoiceNumber);
        Assert.Equal(2, loadedInvoice.Items.Count);

        await service.DeleteInvoiceAsync(fullInvoice.Id);

        Assert.Null(await service.GetInvoiceAsync(fullInvoice.Id));
        var reopened = await service.GetAsync(order.Id);
        Assert.NotNull(reopened);
        Assert.Equal(SalesOrderStatus.PartiallyInvoiced, reopened!.Status);
        Assert.Equal(247.5m, reopened.InvoicedTotal);
        Assert.Equal(247.5m, reopened.RemainingAmount);
        Assert.Equal(2m, reopened.Items[0].RemainingQuantity);
        Assert.Equal(1m, reopened.Items[1].RemainingQuantity);
        Assert.Equal(2, reopened.Invoices.Count);

        var replacement = await service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Full",
            IssueDate = Now.Date.AddDays(4)
        });
        Assert.Equal("INV-2026-0004", replacement.InvoiceNumber);
        Assert.True(replacement.IsFullInvoice);

        await service.DeleteInvoiceAsync(firstInvoice.Id);
        await service.DeleteInvoiceAsync(secondInvoice.Id);
        var onlyFullLeft = await service.GetAsync(order.Id);
        Assert.Equal(247.5m, onlyFullLeft!.InvoicedTotal);
        Assert.Equal(SalesOrderStatus.PartiallyInvoiced, onlyFullLeft.Status);

        await service.DeleteInvoiceAsync(replacement.Id);
        var cleared = await service.GetAsync(order.Id);
        Assert.NotNull(cleared);
        Assert.Equal(SalesOrderStatus.Confirmed, cleared!.Status);
        Assert.Equal(0m, cleared.InvoicedTotal);
        Assert.Equal(0m, cleared.InvoicedSubtotal);
        Assert.Equal(0m, cleared.InvoicedDiscountAmount);
        Assert.Equal(0m, cleared.InvoicedTaxAmount);
        Assert.Equal(495m, cleared.RemainingAmount);
        Assert.All(cleared.Items, item => Assert.Equal(0m, item.InvoicedQuantity));
    }

    [Fact]
    public async Task Rejects_invalid_invoice_lines_modes_and_cancelled_orders()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        harness.AddTenant(tenantId, "acme");
        harness.AddUser(userId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new SalesOrdersService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(Now),
            new FakeInvoiceRenderer(),
            new FakeInvoiceDeliveryService());

        var order = await service.CreateAsync(Request("Invoice guarded", 0m, 0m));
        var lineId = order.Items[0].Id;

        await Assert.ThrowsAsync<ValidationAppException>(() => service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Partial",
            IssueDate = Now.Date,
            Items = [new SalesInvoiceLineRequest { SalesOrderItemId = Guid.NewGuid(), Quantity = 1m }]
        }));

        await Assert.ThrowsAsync<ValidationAppException>(() => service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Partial",
            IssueDate = Now.Date,
            Items = [new SalesInvoiceLineRequest { SalesOrderItemId = lineId, Quantity = 0m }]
        }));

        await Assert.ThrowsAsync<ValidationAppException>(() => service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Partial",
            IssueDate = Now.Date,
            Items = [new SalesInvoiceLineRequest { SalesOrderItemId = lineId, Quantity = 3m }]
        }));

        await Assert.ThrowsAsync<ValidationAppException>(() => service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Partial",
            IssueDate = Now.Date
        }));

        await Assert.ThrowsAsync<ValidationAppException>(() => service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Always",
            IssueDate = Now.Date,
            Items = [new SalesInvoiceLineRequest { SalesOrderItemId = lineId, Quantity = 1m }]
        }));

        await service.UpdateAsync(order.Id, Request("Cancelled order", 0m, 0m, status: SalesOrderStatus.Cancelled));

        await Assert.ThrowsAsync<ValidationAppException>(() => service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Full",
            IssueDate = Now.Date
        }));
        await Assert.ThrowsAsync<ValidationAppException>(() => service.UpdateAsync(order.Id, Request("Edit cancelled", 0m, 0m)));
        await Assert.ThrowsAsync<ValidationAppException>(() => service.CreateAsync(Request(
            "Invalid quotation",
            0m,
            0m,
            quotationId: Guid.NewGuid())));

        Assert.Null(await service.GetAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(Guid.NewGuid(), Request("Missing", 0m, 0m)));
        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateInvoiceAsync(Guid.NewGuid(), new CreateSalesInvoiceRequest
        {
            Mode = "Full",
            IssueDate = Now.Date
        }));
    }

    [Fact]
    public async Task Tenant_isolation_hides_and_blocks_orders_invoices_and_quotations()
    {
        await using var harness = new TestHarness();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();

        harness.AddTenant(tenantA, "alpha");
        harness.AddTenant(tenantB, "beta");
        harness.AddUser(userA, tenantA, isHost: false);
        harness.AddUser(userB, tenantB, isHost: false);

        harness.TenantContext.SetTenant(tenantA, "alpha");
        var quotationA = await AddQuotationAsync(harness, tenantA, userA, "QUOT-2026-0001");
        await harness.Db.SaveChangesAsync();

        var serviceA = new SalesOrdersService(
            harness.Db,
            new FakeCurrentUser(userA, tenantA),
            new FixedClock(Now),
            new FakeInvoiceRenderer(),
            new FakeInvoiceDeliveryService());
        var orderA = await serviceA.CreateAsync(Request("Alpha order", 0m, 0m, quotationId: quotationA.Id));
        var invoiceA = await serviceA.CreateInvoiceAsync(orderA.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Partial",
            IssueDate = Now.Date,
            Items = [new SalesInvoiceLineRequest { SalesOrderItemId = orderA.Items[0].Id, Quantity = 1m }]
        });

        harness.TenantContext.SetTenant(tenantB, "beta");
        var quotationB = await AddQuotationAsync(harness, tenantB, userB, "QUOT-2026-0001");
        await harness.Db.SaveChangesAsync();

        var serviceB = new SalesOrdersService(
            harness.Db,
            new FakeCurrentUser(userB, tenantB),
            new FixedClock(Now),
            new FakeInvoiceRenderer(),
            new FakeInvoiceDeliveryService());
        var orderB = await serviceB.CreateAsync(Request("Beta order", 0m, 0m, quotationId: quotationB.Id));

        Assert.Equal("SO-2026-0001", orderA.OrderNumber);
        Assert.Equal("SO-2026-0001", orderB.OrderNumber);

        var visibleToB = await serviceB.GetAllAsync();
        Assert.Single(visibleToB);
        Assert.Equal(orderB.Id, visibleToB[0].Id);
        Assert.Null(await serviceB.GetAsync(orderA.Id));
        Assert.Null(await serviceB.GetInvoiceAsync(invoiceA.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => serviceB.UpdateAsync(
            orderA.Id,
            Request("Hijack", 0m, 0m)));
        await Assert.ThrowsAsync<NotFoundException>(() => serviceB.DeleteAsync(orderA.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => serviceB.CreateInvoiceAsync(
            orderA.Id,
            new CreateSalesInvoiceRequest { Mode = "Full", IssueDate = Now.Date }));
        await Assert.ThrowsAsync<NotFoundException>(() => serviceB.DeleteInvoiceAsync(invoiceA.Id));
        await Assert.ThrowsAsync<ValidationAppException>(() => serviceB.CreateAsync(Request(
            "Cross-tenant quotation",
            0m,
            0m,
            quotationId: quotationA.Id)));

        var summaryB = await serviceB.GetSummaryAsync();
        Assert.Equal(1, summaryB.OrderCount);
        Assert.Equal(orderB.Total, summaryB.TotalValue);
        Assert.Equal(0m, summaryB.InvoicedValue);

        Assert.Empty(await serviceB.GetAllInvoicesAsync());
        Assert.Equal(0, (await serviceB.GetInvoiceSummaryAsync()).InvoiceCount);
        var invoicesPageB = await serviceB.GetInvoicesPageAsync();
        Assert.DoesNotContain(invoicesPageB.EligibleOrders, option => option.Id == orderA.Id);
        Assert.Contains(invoicesPageB.EligibleOrders, option => option.Id == orderB.Id);

        harness.TenantContext.SetTenant(tenantA, "alpha");
        var visibleToA = await serviceA.GetAllAsync();
        Assert.Single(visibleToA);
        Assert.Equal(orderA.Id, visibleToA[0].Id);
        var loadedInvoice = await serviceA.GetInvoiceAsync(invoiceA.Id);
        Assert.NotNull(loadedInvoice);
        Assert.Equal("INV-2026-0001", loadedInvoice!.InvoiceNumber);
        var summaryA = await serviceA.GetSummaryAsync();
        Assert.Equal(1, summaryA.OrderCount);
        Assert.Equal(invoiceA.Total, summaryA.InvoicedValue);

        var invoicesA = await serviceA.GetAllInvoicesAsync();
        Assert.Single(invoicesA);
        Assert.Equal("Alpha order", invoicesA[0].SalesOrderTitle);
        Assert.Equal("Acme Buyer", invoicesA[0].CustomerName);
        var summaryInvoicesA = await serviceA.GetInvoiceSummaryAsync();
        Assert.Equal(1, summaryInvoicesA.InvoiceCount);
        Assert.Equal(invoiceA.Total, summaryInvoicesA.TotalInvoiced);
    }

    [Fact]
    public async Task Invoice_register_lists_eligible_orders_and_invoice_metadata()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        harness.AddTenant(tenantId, "acme");
        harness.AddUser(userId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new SalesOrdersService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(Now),
            new FakeInvoiceRenderer(),
            new FakeInvoiceDeliveryService());

        var order = await service.CreateAsync(Request(
            "Invoice register order",
            100m,
            10m,
            status: SalesOrderStatus.Confirmed));

        Assert.Equal("SO-2026-0001", order.OrderNumber);
        Assert.Equal(2640m, order.Total);
        Assert.Empty(await service.GetAllInvoicesAsync());

        var initialPage = await service.GetInvoicesPageAsync();
        Assert.Equal(0, initialPage.Summary.InvoiceCount);
        Assert.Equal(Now.Date, initialPage.DefaultIssueDate);
        Assert.Equal(Now.Date.AddDays(14), initialPage.DefaultDueDate);
        var eligible = Assert.Single(initialPage.EligibleOrders);
        Assert.Equal(order.Id, eligible.Id);
        Assert.Equal(order.OrderNumber, eligible.OrderNumber);
        Assert.Equal("Invoice register order", eligible.Title);
        Assert.Equal("Acme Buyer", eligible.CustomerName);
        Assert.Equal("Contoso", eligible.CompanyName);
        Assert.Equal(SalesOrderStatus.Confirmed, eligible.Status);
        Assert.Equal("Confirmed", eligible.StatusLabel);
        Assert.Equal("USD", eligible.Currency);
        Assert.Equal(2640m, eligible.Total);
        Assert.Equal(0m, eligible.InvoicedTotal);
        Assert.Equal(2640m, eligible.RemainingAmount);
        Assert.Equal(2, eligible.RemainingLineCount);

        var partial = await service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Partial",
            IssueDate = Now.Date,
            DueDate = Now.Date.AddDays(14),
            Notes = "Milestone invoice",
            Items =
            [
                new SalesInvoiceLineRequest { SalesOrderItemId = order.Items[0].Id, Quantity = 1m },
                new SalesInvoiceLineRequest { SalesOrderItemId = order.Items[1].Id, Quantity = 1m }
            ]
        });

        Assert.Equal("INV-2026-0001", partial.InvoiceNumber);
        Assert.Equal(1500m, partial.Subtotal);
        Assert.Equal(60m, partial.DiscountAmount);
        Assert.Equal(144m, partial.TaxAmount);
        Assert.Equal(1584m, partial.Total);

        var rows = await service.GetAllInvoicesAsync();
        var row = Assert.Single(rows);
        Assert.Equal(partial.Id, row.Id);
        Assert.Equal("INV-2026-0001", row.InvoiceNumber);
        Assert.Equal(order.Id, row.SalesOrderId);
        Assert.Equal(order.OrderNumber, row.SalesOrderNumber);
        Assert.Equal("Invoice register order", row.SalesOrderTitle);
        Assert.Equal("Acme Buyer", row.CustomerName);
        Assert.Equal("Contoso", row.CompanyName);
        Assert.Equal(partial.IssueDate, row.IssueDate);
        Assert.Equal(partial.DueDate, row.DueDate);
        Assert.Equal("USD", row.Currency);
        Assert.False(row.IsFullInvoice);
        Assert.Equal("Partial invoice", row.TypeLabel);
        Assert.Equal(1584m, row.Total);
        Assert.Equal(2, row.ItemCount);

        var loaded = await service.GetInvoiceAsync(partial.Id);
        Assert.NotNull(loaded);
        Assert.Equal("Invoice register order", loaded!.SalesOrderTitle);
        Assert.Equal("Acme Buyer", loaded.CustomerName);
        Assert.Equal("Contoso", loaded.CompanyName);
        Assert.Equal("buyer@contoso.example", loaded.CustomerEmail);
        Assert.Equal("100 Market Street", loaded.CustomerAddress);
        Assert.Equal("Milestone invoice", loaded.Notes);

        var afterPartialPage = await service.GetInvoicesPageAsync();
        Assert.Equal(1, afterPartialPage.Summary.InvoiceCount);
        Assert.Equal(1, afterPartialPage.Summary.PartialInvoiceCount);
        Assert.Equal(0, afterPartialPage.Summary.FullInvoiceCount);
        Assert.Equal(1584m, afterPartialPage.Summary.TotalInvoiced);
        Assert.Equal(1584m, afterPartialPage.Summary.PartialInvoiceValue);
        Assert.Equal(0m, afterPartialPage.Summary.FullInvoiceValue);
        Assert.Equal(144m, afterPartialPage.Summary.TotalTax);
        Assert.Equal(60m, afterPartialPage.Summary.TotalDiscount);
        Assert.Contains("1 invoice", afterPartialPage.Summary.Insight);

        var stillEligible = Assert.Single(afterPartialPage.EligibleOrders);
        Assert.Equal(order.Id, stillEligible.Id);
        Assert.Equal(SalesOrderStatus.PartiallyInvoiced, stillEligible.Status);
        Assert.Equal("Partially invoiced", stillEligible.StatusLabel);
        Assert.Equal(1584m, stillEligible.InvoicedTotal);
        Assert.Equal(1056m, stillEligible.RemainingAmount);
        Assert.Equal(1, stillEligible.RemainingLineCount);

        var full = await service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Full",
            IssueDate = Now.Date.AddDays(1)
        });

        Assert.Equal("INV-2026-0002", full.InvoiceNumber);
        Assert.True(full.IsFullInvoice);
        Assert.Equal(1056m, full.Total);

        var closedPage = await service.GetInvoicesPageAsync();
        Assert.Empty(closedPage.EligibleOrders);
        Assert.Equal(2, closedPage.Summary.InvoiceCount);
        Assert.Equal(1, closedPage.Summary.FullInvoiceCount);
        Assert.Equal(1, closedPage.Summary.PartialInvoiceCount);
        Assert.Equal(2640m, closedPage.Summary.TotalInvoiced);
        Assert.Equal(1056m, closedPage.Summary.FullInvoiceValue);
        Assert.Equal(1584m, closedPage.Summary.PartialInvoiceValue);
        Assert.Equal(240m, closedPage.Summary.TotalTax);
        Assert.Equal(100m, closedPage.Summary.TotalDiscount);

        var fullRows = await service.GetAllInvoicesAsync();
        Assert.Equal(2, fullRows.Count);
        Assert.Contains(fullRows, invoiceRow =>
            invoiceRow.Id == full.Id &&
            invoiceRow.IsFullInvoice &&
            invoiceRow.TypeLabel == "Full invoice" &&
            invoiceRow.Total == 1056m);

        await service.DeleteInvoiceAsync(full.Id);
        var reopenedPage = await service.GetInvoicesPageAsync();
        Assert.Equal(1, reopenedPage.Summary.InvoiceCount);
        Assert.Equal(0, reopenedPage.Summary.FullInvoiceCount);
        Assert.Equal(1584m, reopenedPage.Summary.TotalInvoiced);
        Assert.Equal(order.Id, Assert.Single(reopenedPage.EligibleOrders).Id);

        await service.DeleteInvoiceAsync(partial.Id);
        var clearedPage = await service.GetInvoicesPageAsync();
        Assert.Equal(0, clearedPage.Summary.InvoiceCount);
        Assert.Equal(0m, clearedPage.Summary.TotalInvoiced);
        Assert.Equal(order.Id, Assert.Single(clearedPage.EligibleOrders).Id);
        Assert.Empty(await service.GetAllInvoicesAsync());
    }

    [Fact]
    public async Task Creates_customer_collections_allocated_across_multiple_invoices()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        harness.AddTenant(tenantId, "acme");
        harness.AddUser(userId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new SalesOrdersService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(Now),
            new FakeInvoiceRenderer(),
            new FakeInvoiceDeliveryService());

        var order = await service.CreateAsync(Request(
            title: "Collection order",
            discount: 0m,
            taxPercent: 0m,
            status: SalesOrderStatus.Confirmed));

        var implementation = order.Items[0];
        var training = order.Items[1];

        var firstInvoice = await service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Partial",
            IssueDate = Now.Date,
            Items = [new SalesInvoiceLineRequest { SalesOrderItemId = implementation.Id, Quantity = 1m }]
        });
        var secondInvoice = await service.CreateInvoiceAsync(order.Id, new CreateSalesInvoiceRequest
        {
            Mode = "Partial",
            IssueDate = Now.Date,
            Items = [new SalesInvoiceLineRequest { SalesOrderItemId = training.Id, Quantity = 1m }]
        });

        Assert.Equal(1000m, firstInvoice.Total);
        Assert.Equal(500m, secondInvoice.Total);

        var orderRow = Assert.Single(await service.GetAllAsync());
        Assert.Equal(2, orderRow.InvoiceCount);
        Assert.Equal(2, orderRow.DueInvoiceCount);

        var collection = await service.CreateCustomerCollectionAsync(new CreateCustomerCollectionRequest
        {
            CollectionDate = Now.Date,
            PaymentMethod = "Bank Transfer",
            Reference = "REF-0001",
            Notes = "First payment",
            Amount = 600m,
            Allocations =
            [
                new CustomerCollectionAllocationRequest { SalesInvoiceId = firstInvoice.Id, Amount = 400m },
                new CustomerCollectionAllocationRequest { SalesInvoiceId = secondInvoice.Id, Amount = 200m }
            ]
        });

        Assert.StartsWith("COL-2026-", collection.CollectionNumber);
        Assert.Equal("Acme Buyer", collection.CustomerName);
        Assert.Equal("Contoso", collection.CompanyName);
        Assert.Equal("buyer@contoso.example", collection.CustomerEmail);
        Assert.Equal("USD", collection.Currency);
        Assert.Equal(600m, collection.Amount);
        Assert.Equal(2, collection.Allocations.Count);

        var firstAllocation = collection.Allocations.Single(x => x.SalesInvoiceId == firstInvoice.Id);
        Assert.Equal(400m, firstAllocation.AllocatedAmount);
        Assert.Equal(600m, firstAllocation.InvoiceDueAmount);

        var secondAllocation = collection.Allocations.Single(x => x.SalesInvoiceId == secondInvoice.Id);
        Assert.Equal(200m, secondAllocation.AllocatedAmount);
        Assert.Equal(300m, secondAllocation.InvoiceDueAmount);

        var summary = await service.GetCustomerCollectionSummaryAsync();
        Assert.Equal(1, summary.CollectionCount);
        Assert.Equal(600m, summary.TotalCollected);
        Assert.Equal(600m, summary.TotalAllocated);
        Assert.Equal(0m, summary.UnallocatedAmount);
        Assert.Equal(2, summary.OutstandingInvoiceCount);
        Assert.Equal(900m, summary.OutstandingInvoiceBalance);

        var eligible = await service.GetEligibleCollectionInvoicesAsync();
        Assert.Equal(2, eligible.Count);
        Assert.Equal(600m, eligible.Single(x => x.InvoiceId == firstInvoice.Id).OutstandingAmount);
        Assert.Equal(300m, eligible.Single(x => x.InvoiceId == secondInvoice.Id).OutstandingAmount);

        var secondCollection = await service.CreateCustomerCollectionAsync(new CreateCustomerCollectionRequest
        {
            CollectionDate = Now.Date,
            PaymentMethod = "Cash",
            Amount = 900m,
            Allocations =
            [
                new CustomerCollectionAllocationRequest { SalesInvoiceId = firstInvoice.Id, Amount = 600m },
                new CustomerCollectionAllocationRequest { SalesInvoiceId = secondInvoice.Id, Amount = 300m }
            ]
        });

        Assert.Equal(2, (await service.GetAllCustomerCollectionsAsync()).Count);
        Assert.Equal(0, (await service.GetAllAsync()).Single().DueInvoiceCount);
        Assert.Empty(await service.GetEligibleCollectionInvoicesAsync());

        summary = await service.GetCustomerCollectionSummaryAsync();
        Assert.Equal(2, summary.CollectionCount);
        Assert.Equal(1500m, summary.TotalCollected);
        Assert.Equal(1500m, summary.TotalAllocated);
        Assert.Equal(0m, summary.UnallocatedAmount);
        Assert.Equal(0, summary.OutstandingInvoiceCount);
        Assert.Equal(0m, summary.OutstandingInvoiceBalance);

        var overAllocation = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateCustomerCollectionAsync(new CreateCustomerCollectionRequest
            {
                CollectionDate = Now.Date,
                Amount = 1m,
                Allocations =
                [
                    new CustomerCollectionAllocationRequest { SalesInvoiceId = firstInvoice.Id, Amount = 1m }
                ]
            }));
        Assert.Contains("cannot exceed its outstanding balance", string.Join(" ", overAllocation.Errors));

        await service.DeleteCustomerCollectionAsync(secondCollection.Id);
        Assert.Equal(2, (await service.GetAllAsync()).Single().DueInvoiceCount);
        Assert.Equal(2, (await service.GetEligibleCollectionInvoicesAsync()).Count);

        await service.DeleteCustomerCollectionAsync(collection.Id);
        Assert.Empty(await service.GetAllCustomerCollectionsAsync());
        Assert.Equal(2, (await service.GetEligibleCollectionInvoicesAsync()).Count);
        Assert.Equal(2, (await service.GetAllAsync()).Single().DueInvoiceCount);
    }

    private static async Task<CrmSalesDocuments> AddQuotationAsync(
        TestHarness harness,
        Guid tenantId,
        Guid userId,
        string documentNumber)
    {
        var quotation = new CrmSalesDocuments
        {
            TenantId = tenantId,
            DocumentType = SalesDocumentType.Quotation,
            DocumentNumber = documentNumber,
            Title = "Implementation quotation",
            Status = SalesDocumentStatus.Accepted,
            CustomerName = "Acme Lead",
            CompanyName = "Contoso",
            CustomerEmail = "buyer@contoso.example",
            CustomerPhone = "+1 555 0100",
            CustomerAddress = "100 Market Street",
            IssueDate = Now.Date,
            ValidUntil = Now.Date.AddDays(14),
            Currency = "USD",
            Subtotal = 2500m,
            DiscountAmount = 0m,
            TaxPercent = 0m,
            TaxAmount = 0m,
            Total = 2500m,
            CreationTime = Now,
            CreatorId = userId,
            Items =
            [
                new CrmSalesDocumentItems
                {
                    TenantId = tenantId,
                    Position = 1,
                    Description = "Implementation",
                    Quantity = 2m,
                    UnitPrice = 1000m,
                    LineTotal = 2000m,
                    CreationTime = Now,
                    CreatorId = userId
                },
                new CrmSalesDocumentItems
                {
                    TenantId = tenantId,
                    Position = 2,
                    Description = "Training",
                    Quantity = 1m,
                    UnitPrice = 500m,
                    LineTotal = 500m,
                    CreationTime = Now,
                    CreatorId = userId
                }
            ]
        };
        quotation.Items[0].SalesDocumentId = quotation.Id;
        quotation.Items[1].SalesDocumentId = quotation.Id;
        harness.Db.CrmSalesDocuments.Add(quotation);
        await harness.Db.SaveChangesAsync();
        return quotation;
    }

    private static SalesOrderRequest Request(
        string title,
        decimal discount,
        decimal taxPercent,
        Guid? quotationId = null,
        decimal quantity = 2m,
        decimal unitPrice = 1000m,
        bool includeTraining = true,
        SalesOrderStatus status = SalesOrderStatus.Draft)
    {
        var items = new List<SalesOrderItemRequest>
        {
            new()
            {
                Description = "Implementation",
                Quantity = quantity,
                UnitPrice = unitPrice
            }
        };

        if (includeTraining)
        {
            items.Add(new SalesOrderItemRequest
            {
                Description = "Training",
                Quantity = 1m,
                UnitPrice = 500m
            });
        }

        return new SalesOrderRequest
        {
            QuotationId = quotationId,
            Title = title,
            CustomerName = "Acme Buyer",
            CompanyName = "Contoso",
            CustomerEmail = "buyer@contoso.example",
            CustomerPhone = "+1 555 0100",
            CustomerAddress = "100 Market Street",
            IssueDate = Now.Date,
            DeliveryDate = Now.Date.AddDays(7),
            Currency = "USD",
            Notes = "Order notes",
            Terms = "Net 30",
            DiscountAmount = discount,
            TaxPercent = taxPercent,
            Status = status,
            Items = items
        };
    }

    private sealed class FakeInvoiceRenderer : ISalesInvoicePdfRenderer
    {
        public byte[] Render(SalesInvoiceDto invoice) =>
            System.Text.Encoding.ASCII.GetBytes($"%PDF-1.4 {invoice.InvoiceNumber}");
    }

    private sealed class FakeInvoiceDeliveryService : ISalesInvoiceDeliveryService
    {
        public Task<SalesDocumentSendResultDto> SendAsync(
            SalesInvoiceDto invoice,
            SalesDocumentChannel channel,
            string recipient,
            string? message,
            byte[] pdf,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new SalesDocumentSendResultDto(
                Delivered: false,
                ManualAction: true,
                Channel: channel.ToString(),
                ChannelLabel: channel == SalesDocumentChannel.WhatsApp ? "WhatsApp" : "Email",
                Recipient: recipient,
                Message: "Ready to share.",
                ShareUrl: $"https://wa.me/{recipient}",
                OutboxFile: null));
    }

    private sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }

    private sealed class FakeCurrentUser(Guid? userId, Guid? tenantId) : ICurrentUserService
    {
        public Guid? UserId { get; } = userId;
        public string? UserName => "seller@example.test";
        public string? DisplayName => "Order Taker";
        public Guid? TenantId { get; } = tenantId;
        public string? TenantSlug => "acme";
        public bool IsHost => false;
        public bool IsAuthenticated => true;
    }
}
