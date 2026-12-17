using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Domain.CRM.Entities;
using MultiTERP.Infrastructure.Documents;
using MultiTERP.Shared.Enums;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class SalesDocumentsServiceTests
{
    [Fact]
    public async Task Create_numbers_documents_per_type_and_recomputes_totals()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var now = new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);

        harness.AddTenant(tenantId, "acme");
        harness.AddUser(userId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");

        var user = await harness.Db.Users.FindAsync(userId);
        user!.DisplayName = "Seller One";

        var serviceId = Guid.NewGuid();
        harness.Db.Services.Add(new CrmServices
        {
            Id = serviceId,
            TenantId = tenantId,
            Name = "Implementation",
            Description = "Rollout services",
            IsActive = true
        });

        var leadId = Guid.NewGuid();
        harness.Db.CrmLeads.Add(new CrmLeads
        {
            Id = leadId,
            TenantId = tenantId,
            Name = "Acme Lead",
            CompanyName = "Contoso",
            Email = "lead@contoso.example",
            Phone = "+1 555 0100",
            EstimatedBudget = 12000m,
            CustomerTypeId = Guid.NewGuid(),
            LeadSourceId = Guid.NewGuid(),
            LeadStageId = Guid.NewGuid(),
            ServiceId = serviceId,
            CreationTime = now
        });

        await harness.Db.SaveChangesAsync();

        var renderer = new FakePdfRenderer();
        var delivery = new FakeDeliveryService();
        var service = new SalesDocumentsService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(now),
            renderer,
            delivery);

        var proposal = await service.CreateAsync(SalesDocumentType.Proposal, Request(
            title: "Rollout proposal",
            leadId: leadId,
            discount: 150m,
            taxPercent: 10m));

        Assert.Equal("PROP-2026-0001", proposal.DocumentNumber);
        Assert.Equal("Proposal", proposal.TypeLabel);
        Assert.Equal("Draft", proposal.StatusLabel);
        Assert.Equal("Seller One", proposal.PreparedBy);
        Assert.Equal(2500m, proposal.Subtotal);
        Assert.Equal(150m, proposal.DiscountAmount);
        Assert.Equal(235m, proposal.TaxAmount);
        Assert.Equal(2585m, proposal.Total);
        Assert.Collection(
            proposal.Items,
            item =>
            {
                Assert.Equal(1, item.Position);
                Assert.Equal("Implementation", item.Description);
                Assert.Equal(2000m, item.LineTotal);
            },
            item =>
            {
                Assert.Equal(2, item.Position);
                Assert.Equal("Training", item.Description);
                Assert.Equal(500m, item.LineTotal);
            });

        var quotation = await service.CreateAsync(SalesDocumentType.Quotation, Request(
            title: "Implementation quote",
            discount: 0m,
            taxPercent: 5m,
            quantity: 3m,
            unitPrice: 100m,
            includeTraining: false));

        Assert.Equal("QUOT-2026-0001", quotation.DocumentNumber);
        Assert.Equal("Quotation", quotation.TypeLabel);
        Assert.Equal(300m, quotation.Subtotal);
        Assert.Equal(15m, quotation.TaxAmount);
        Assert.Equal(315m, quotation.Total);

        var page = await service.GetPageAsync(SalesDocumentType.Proposal);
        Assert.Equal(SalesDocumentType.Proposal, page.DocumentType);
        Assert.Equal(1, page.Summary.DocumentCount);
        Assert.Equal(2585m, page.Summary.TotalValue);
        Assert.Equal(1, page.Summary.DraftCount);
        Assert.Contains("1 proposal", page.Summary.Insight);
        Assert.Contains(page.Leads, lead => lead.Id == leadId && lead.ServiceName == "Implementation");
        Assert.Contains(page.Services, s => s.Id == serviceId);

        var quotationPage = await service.GetPageAsync(SalesDocumentType.Quotation);
        Assert.Equal(1, quotationPage.Summary.DocumentCount);
        Assert.Equal(315m, quotationPage.Summary.TotalValue);

        var capped = await service.CreateAsync(SalesDocumentType.Proposal, Request(
            title: "Zero total proposal",
            discount: 9000m,
            taxPercent: 100m));

        Assert.Equal("PROP-2026-0002", capped.DocumentNumber);
        Assert.Equal(2500m, capped.Subtotal);
        Assert.Equal(2500m, capped.DiscountAmount);
        Assert.Equal(0m, capped.TaxAmount);
        Assert.Equal(0m, capped.Total);
    }

    [Fact]
    public async Task Update_replaces_items_and_delete_soft_deletes_document_and_items()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var now = new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);

        harness.AddTenant(tenantId, "acme");
        harness.AddUser(userId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new SalesDocumentsService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(now),
            new FakePdfRenderer(),
            new FakeDeliveryService());

        var created = await service.CreateAsync(SalesDocumentType.Quotation, Request(
            title: "Initial quote",
            discount: 0m,
            taxPercent: 0m));

        Assert.Equal("QUOT-2026-0001", created.DocumentNumber);

        await service.UpdateAsync(SalesDocumentType.Quotation, created.Id, new SalesDocumentRequest
        {
            Title = "Revised quote",
            CustomerName = "Acme Lead",
            CustomerEmail = "buyer@acme.example",
            IssueDate = now.Date.AddDays(1),
            ValidUntil = now.Date.AddDays(20),
            Currency = "eur",
            DiscountAmount = 100m,
            TaxPercent = 10m,
            Status = SalesDocumentStatus.Accepted,
            Notes = "Revised scope",
            Terms = "Net 30",
            Items =
            [
                new SalesDocumentItemRequest
                {
                    Description = "Premium support",
                    Quantity = 4m,
                    UnitPrice = 250m
                }
            ]
        });

        var updated = await service.GetAsync(SalesDocumentType.Quotation, created.Id);

        Assert.NotNull(updated);
        Assert.Equal(created.DocumentNumber, updated!.DocumentNumber);
        Assert.Equal("Revised quote", updated.Title);
        Assert.Equal("EUR", updated.Currency);
        Assert.Equal("Accepted", updated.StatusLabel);
        Assert.Equal("success", updated.StatusTone);
        Assert.Equal(1000m, updated.Subtotal);
        Assert.Equal(100m, updated.DiscountAmount);
        Assert.Equal(90m, updated.TaxAmount);
        Assert.Equal(990m, updated.Total);
        Assert.Single(updated.Items);
        Assert.Equal("Premium support", updated.Items[0].Description);
        Assert.Equal(1, updated.Items[0].Position);

        var summary = await service.GetSummaryAsync(SalesDocumentType.Quotation);
        Assert.Equal(1, summary.DocumentCount);
        Assert.Equal(1, summary.AcceptedCount);
        Assert.Equal(990m, summary.AcceptedValue);
        Assert.Equal(990m, summary.TotalValue);

        await service.DeleteAsync(SalesDocumentType.Quotation, created.Id);

        Assert.Null(await service.GetAsync(SalesDocumentType.Quotation, created.Id));
        Assert.Empty(await service.GetAllAsync(SalesDocumentType.Quotation));

        var item = await harness.Db.CrmSalesDocumentItems.IgnoreQueryFilters().SingleAsync();
        Assert.True(item.IsDeleted);
        Assert.Equal(userId, item.DeleterId);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateAsync(SalesDocumentType.Quotation, created.Id, Request(
                title: "Missing",
                discount: 0m,
                taxPercent: 0m)));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.DeleteAsync(SalesDocumentType.Quotation, created.Id));
    }

    [Fact]
    public async Task Tenant_isolation_hides_and_blocks_other_tenants_documents()
    {
        await using var harness = new TestHarness();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        var now = new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);

        harness.AddTenant(tenantA, "alpha");
        harness.AddTenant(tenantB, "beta");
        harness.AddUser(userA, tenantA, isHost: false);
        harness.AddUser(userB, tenantB, isHost: false);

        var delivery = new FakeDeliveryService();

        harness.TenantContext.SetTenant(tenantA, "alpha");
        var serviceA = new SalesDocumentsService(
            harness.Db,
            new FakeCurrentUser(userA, tenantA),
            new FixedClock(now),
            new FakePdfRenderer(),
            delivery);
        var documentA = await serviceA.CreateAsync(SalesDocumentType.Quotation, Request(
            title: "Alpha quote",
            discount: 0m,
            taxPercent: 0m));

        harness.TenantContext.SetTenant(tenantB, "beta");
        var serviceB = new SalesDocumentsService(
            harness.Db,
            new FakeCurrentUser(userB, tenantB),
            new FixedClock(now),
            new FakePdfRenderer(),
            delivery);
        var documentB = await serviceB.CreateAsync(SalesDocumentType.Quotation, Request(
            title: "Beta quote",
            discount: 0m,
            taxPercent: 0m));

        Assert.Equal("QUOT-2026-0001", documentA.DocumentNumber);
        Assert.Equal("QUOT-2026-0001", documentB.DocumentNumber);

        var visibleToB = await serviceB.GetAllAsync(SalesDocumentType.Quotation);
        Assert.Single(visibleToB);
        Assert.Equal(documentB.Id, visibleToB[0].Id);

        Assert.Null(await serviceB.GetAsync(SalesDocumentType.Quotation, documentA.Id));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            serviceB.UpdateAsync(SalesDocumentType.Quotation, documentA.Id, Request(
                title: "Hijack",
                discount: 0m,
                taxPercent: 0m)));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            serviceB.DeleteAsync(SalesDocumentType.Quotation, documentA.Id));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            serviceB.DownloadPdfAsync(SalesDocumentType.Quotation, documentA.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => serviceB.SendAsync(
            SalesDocumentType.Quotation,
            documentA.Id,
            new SendSalesDocumentRequest
            {
                Channel = "Email",
                Recipient = "buyer@example.test"
            }));

        harness.TenantContext.SetTenant(tenantA, "alpha");
        var visibleToA = await serviceA.GetAllAsync(SalesDocumentType.Quotation);
        Assert.Single(visibleToA);
        Assert.Equal(documentA.Id, visibleToA[0].Id);
        Assert.Equal("Alpha quote", (await serviceA.GetAsync(SalesDocumentType.Quotation, documentA.Id))!.Title);
        Assert.Empty(await serviceA.GetAllAsync(SalesDocumentType.Proposal));
    }

    [Fact]
    public async Task Send_marks_document_sent_only_when_delivery_succeeds()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var now = new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);

        harness.AddTenant(tenantId, "acme");
        harness.AddUser(userId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");

        var renderer = new FakePdfRenderer();
        var delivery = new FakeDeliveryService { Delivered = true };
        var service = new SalesDocumentsService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(now),
            renderer,
            delivery);

        var created = await service.CreateAsync(SalesDocumentType.Proposal, Request(
            title: "Sendable proposal",
            discount: 0m,
            taxPercent: 0m));

        var result = await service.SendAsync(
            SalesDocumentType.Proposal,
            created.Id,
            new SendSalesDocumentRequest
            {
                Channel = "email",
                Recipient = "buyer@contoso.example",
                Message = "Please review."
            });

        Assert.True(result.Delivered);
        Assert.False(result.ManualAction);
        Assert.Equal("Email", result.Channel);
        Assert.Equal("buyer@contoso.example", delivery.LastRecipient);
        Assert.Equal(SalesDocumentChannel.Email, delivery.LastChannel);
        Assert.Equal("Please review.", delivery.LastMessage);
        Assert.NotNull(delivery.LastPdf);
        Assert.Equal("PROP-2026-0001", delivery.LastDocument?.DocumentNumber);
        Assert.Equal("Sendable proposal", renderer.LastDocument?.Title);

        var sent = await service.GetAsync(SalesDocumentType.Proposal, created.Id);
        Assert.NotNull(sent);
        Assert.Equal("Sent", sent!.StatusLabel);
        Assert.Equal(SalesDocumentChannel.Email, sent.SentChannel);
        Assert.Equal("Email", sent.ChannelLabel);
        Assert.Equal("buyer@contoso.example", sent.SentTo);
        Assert.Equal(now, sent.SentAt);

        delivery.Delivered = false;
        var second = await service.CreateAsync(SalesDocumentType.Quotation, Request(
            title: "WhatsApp quote",
            discount: 0m,
            taxPercent: 0m));
        var manual = await service.SendAsync(
            SalesDocumentType.Quotation,
            second.Id,
            new SendSalesDocumentRequest
            {
                Channel = "WhatsApp",
                Recipient = "+1 555 0100"
            });

        Assert.False(manual.Delivered);
        Assert.True(manual.ManualAction);
        Assert.Equal("WhatsApp", manual.ChannelLabel);
        Assert.StartsWith("https://wa.me/", manual.ShareUrl);

        var stillDraft = await service.GetAsync(SalesDocumentType.Quotation, second.Id);
        Assert.Equal("Draft", stillDraft!.StatusLabel);
        Assert.Null(stillDraft.SentAt);
        Assert.Null(stillDraft.SentTo);

        await Assert.ThrowsAsync<ValidationAppException>(() => service.SendAsync(
            SalesDocumentType.Quotation,
            second.Id,
            new SendSalesDocumentRequest { Channel = "Carrier pigeon", Recipient = "x" }));
        await Assert.ThrowsAsync<ValidationAppException>(() => service.SendAsync(
            SalesDocumentType.Quotation,
            second.Id,
            new SendSalesDocumentRequest { Channel = "Email", Recipient = "not-an-email" }));
        await Assert.ThrowsAsync<ValidationAppException>(() => service.SendAsync(
            SalesDocumentType.Quotation,
            second.Id,
            new SendSalesDocumentRequest { Channel = "WhatsApp", Recipient = "12" }));
    }

    [Fact]
    public async Task Email_delivery_falls_back_to_local_outbox_and_whatsapp_returns_share_link()
    {
        var tempDir = Path.Combine(
            Path.GetTempPath(),
            "multiterp-sales-docs-" + Guid.NewGuid().ToString("N"));

        try
        {
            var configuration = new FakeConfiguration(new Dictionary<string, string?>
            {
                ["DocumentDelivery:OutboxPath"] = tempDir,
                ["DocumentDelivery:Email:Host"] = "",
                ["DocumentDelivery:WhatsApp:PhoneNumberId"] = "",
                ["DocumentDelivery:WhatsApp:AccessToken"] = ""
            });

            var delivery = new SalesDocumentDeliveryService(configuration);
            var document = SampleDocument();
            var pdf = Encoding.ASCII.GetBytes("%PDF-1.4\nsample\n%%EOF");

            var email = await delivery.SendAsync(
                document,
                SalesDocumentChannel.Email,
                "buyer@contoso.example",
                "Please review the attached proposal.",
                pdf);

            Assert.True(email.Delivered);
            Assert.False(email.ManualAction);
            Assert.Equal("Email", email.Channel);
            Assert.Equal("Email", email.ChannelLabel);
            Assert.Equal("buyer@contoso.example", email.Recipient);
            Assert.NotNull(email.OutboxFile);
            Assert.Contains("outbox", email.Message);
            Assert.True(File.Exists(Path.Combine(tempDir, email.OutboxFile!)));
            Assert.True(File.Exists(Path.Combine(tempDir, "PROP-2026-0100.pdf")));
            Assert.Equal(pdf, await File.ReadAllBytesAsync(Path.Combine(tempDir, "PROP-2026-0100.pdf")));

            var eml = await File.ReadAllTextAsync(Path.Combine(tempDir, email.OutboxFile!));
            Assert.Contains("To: buyer@contoso.example", eml);
            Assert.Contains("multipart/mixed", eml);
            Assert.Contains("Content-Disposition: attachment; filename=\"PROP-2026-0100.pdf\"", eml);

            var whatsapp = await delivery.SendAsync(
                document,
                SalesDocumentChannel.WhatsApp,
                "+1 (555) 0100",
                "Here is your proposal.",
                pdf);

            Assert.False(whatsapp.Delivered);
            Assert.True(whatsapp.ManualAction);
            Assert.Equal("WhatsApp", whatsapp.Channel);
            Assert.Equal("WhatsApp", whatsapp.ChannelLabel);
            Assert.StartsWith("https://wa.me/15550100?text=", whatsapp.ShareUrl);
            Assert.Contains("PROP-2026-0100", Uri.UnescapeDataString(whatsapp.ShareUrl!));
            Assert.Contains("Here is your proposal.", Uri.UnescapeDataString(whatsapp.ShareUrl!));
            Assert.Null(whatsapp.OutboxFile);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void Pdf_renderer_creates_branded_pdf_bytes()
    {
        var renderer = new SalesDocumentPdfRenderer();
        var bytes = renderer.Render(SampleDocument());

        Assert.True(bytes.Length > 1000);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(bytes, 0, 4));
    }

    private static SalesDocumentRequest Request(
        string title,
        decimal discount,
        decimal taxPercent,
        Guid? leadId = null,
        decimal quantity = 2m,
        decimal unitPrice = 1000m,
        bool includeTraining = true)
    {
        var items = new List<SalesDocumentItemRequest>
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
            items.Add(new SalesDocumentItemRequest
            {
                Description = "Training",
                Quantity = 1m,
                UnitPrice = 500m
            });
        }

        return new SalesDocumentRequest
        {
            Title = title,
            LeadId = leadId,
            CustomerName = "Acme Lead",
            CompanyName = "Contoso",
            CustomerEmail = "buyer@contoso.example",
            CustomerPhone = "+1 555 0100",
            CustomerAddress = "100 Market Street",
            IssueDate = new DateTime(2026, 12, 17),
            ValidUntil = new DateTime(2026, 12, 31),
            Currency = "USD",
            Notes = "Scope notes",
            Terms = "Net 30",
            DiscountAmount = discount,
            TaxPercent = taxPercent,
            Items = items
        };
    }

    private static SalesDocumentDto SampleDocument() => new(
        Id: Guid.NewGuid(),
        DocumentType: SalesDocumentType.Proposal,
        TypeLabel: "Proposal",
        DocumentNumber: "PROP-2026-0100",
        Title: "Enterprise rollout proposal",
        Status: SalesDocumentStatus.Draft,
        StatusLabel: "Draft",
        StatusTone: "muted",
        CustomerName: "Acme Lead",
        CompanyName: "Contoso",
        CustomerEmail: "buyer@contoso.example",
        CustomerPhone: "+1 555 0100",
        CustomerAddress: "100 Market Street",
        LeadId: null,
        IssueDate: new DateTime(2026, 12, 17),
        ValidUntil: new DateTime(2026, 12, 31),
        Currency: "USD",
        Notes: "Scope notes",
        Terms: "Net 30",
        DiscountAmount: 100m,
        TaxPercent: 10m,
        Subtotal: 2500m,
        TaxAmount: 240m,
        Total: 2640m,
        SentAt: null,
        SentChannel: null,
        ChannelLabel: null,
        SentTo: null,
        PreparedBy: "Seller One",
        CreationTime: new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc),
        Items:
        [
            new SalesDocumentItemDto(Guid.NewGuid(), 1, "Implementation", 2m, 1000m, 2000m),
            new SalesDocumentItemDto(Guid.NewGuid(), 2, "Training", 1m, 500m, 500m)
        ]);

    private sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }

    private sealed class FakeCurrentUser(Guid? userId, Guid? tenantId) : ICurrentUserService
    {
        public Guid? UserId { get; } = userId;
        public string? UserName => "seller@example.test";
        public string? DisplayName => "Seller One";
        public Guid? TenantId { get; } = tenantId;
        public string? TenantSlug => "acme";
        public bool IsHost => false;
        public bool IsAuthenticated => true;
    }

    private sealed class FakeConfiguration : IConfiguration
    {
        private readonly Dictionary<string, string?> _values;

        public FakeConfiguration(Dictionary<string, string?> values)
        {
            _values = new Dictionary<string, string?>(values, StringComparer.OrdinalIgnoreCase);
        }

        public string? this[string key]
        {
            get => _values.TryGetValue(key, out var value) ? value : null;
            set => _values[key] = value;
        }

        public IEnumerable<IConfigurationSection> GetChildren() => [];

        public IChangeToken GetReloadToken() => new CancellationChangeToken(CancellationToken.None);

        public IConfigurationSection GetSection(string key) => new FakeConfigurationSection(this, key);
    }

    private sealed class FakeConfigurationSection(IConfiguration root, string path) : IConfigurationSection
    {
        public string? this[string key]
        {
            get => root[path + ":" + key];
            set => root[path + ":" + key] = value;
        }

        public string Key => path.Contains(':') ? path[(path.LastIndexOf(':') + 1)..] : path;
        public string Path => path;
        public string? Value
        {
            get => root[path];
            set => root[path] = value;
        }

        public IEnumerable<IConfigurationSection> GetChildren() => [];

        public IChangeToken GetReloadToken() => new CancellationChangeToken(CancellationToken.None);

        public IConfigurationSection GetSection(string key) =>
            new FakeConfigurationSection(root, path + ":" + key);
    }

    private sealed class FakePdfRenderer : ISalesDocumentPdfRenderer
    {
        public SalesDocumentDto? LastDocument { get; private set; }

        public byte[] Render(SalesDocumentDto document)
        {
            LastDocument = document;
            return Encoding.ASCII.GetBytes("%PDF-1.4 fake");
        }
    }

    private sealed class FakeDeliveryService : ISalesDocumentDeliveryService
    {
        public bool Delivered { get; set; } = true;
        public SalesDocumentDto? LastDocument { get; private set; }
        public SalesDocumentChannel? LastChannel { get; private set; }
        public string? LastRecipient { get; private set; }
        public string? LastMessage { get; private set; }
        public byte[]? LastPdf { get; private set; }

        public Task<SalesDocumentSendResultDto> SendAsync(
            SalesDocumentDto document,
            SalesDocumentChannel channel,
            string recipient,
            string? message,
            byte[] pdf,
            CancellationToken cancellationToken = default)
        {
            LastDocument = document;
            LastChannel = channel;
            LastRecipient = recipient;
            LastMessage = message;
            LastPdf = pdf;

            return Task.FromResult(new SalesDocumentSendResultDto(
                Delivered: Delivered,
                ManualAction: !Delivered,
                Channel: channel.ToString(),
                ChannelLabel: channel.ToLabel(),
                Recipient: recipient,
                Message: Delivered ? "Delivered." : "Share manually.",
                ShareUrl: Delivered ? null : "https://wa.me/15550100?text=share",
                OutboxFile: null));
        }
    }
}
