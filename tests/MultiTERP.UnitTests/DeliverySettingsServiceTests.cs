using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using MultiTERP.Application.Administration.DTOs;
using MultiTERP.Application.Administration.Services;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Infrastructure.Documents;
using MultiTERP.Shared.Enums;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class DeliverySettingsServiceTests
{
    [Fact]
    public async Task Save_masks_secrets_preserves_blank_values_and_clears_on_request()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.AddUser(userId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");
        await harness.Db.SaveChangesAsync();

        var service = new DeliverySettingsService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc)));

        var initial = await service.GetAsync();
        Assert.False(initial.EmailEnabled);
        Assert.False(initial.HasEmailPassword);
        Assert.Equal(587, initial.EmailPort);
        Assert.Equal("v20.0", initial.WhatsAppApiVersion);

        var saved = await service.SaveAsync(new SaveDeliverySettingsRequest
        {
            EmailEnabled = true,
            EmailHost = "smtp.example.test",
            EmailPort = 465,
            EmailUseSsl = true,
            EmailUserName = "apikey",
            EmailPassword = "smtp-secret-value",
            EmailFromAddress = "sales@example.test",
            EmailFromName = "Acme Sales",
            WhatsAppEnabled = true,
            WhatsAppPhoneNumberId = "1234567890",
            WhatsAppAccessToken = "wa-secret-value",
            WhatsAppApiVersion = "v21.0"
        });

        Assert.True(saved.EmailEnabled);
        Assert.Equal("smtp.example.test", saved.EmailHost);
        Assert.Equal(465, saved.EmailPort);
        Assert.True(saved.HasEmailPassword);
        Assert.True(saved.HasWhatsAppAccessToken);
        Assert.DoesNotContain("smtp-secret-value", JsonSerializer.Serialize(saved));
        Assert.DoesNotContain("wa-secret-value", JsonSerializer.Serialize(saved));

        // Blank secrets keep the stored values; other fields still update.
        var updated = await service.SaveAsync(new SaveDeliverySettingsRequest
        {
            EmailEnabled = true,
            EmailHost = "smtp2.example.test",
            EmailPort = 587,
            EmailUseSsl = false,
            EmailUserName = "apikey",
            EmailPassword = "   ",
            EmailFromAddress = "sales@example.test",
            EmailFromName = "Acme Sales",
            WhatsAppEnabled = true,
            WhatsAppPhoneNumberId = "2234567890",
            WhatsAppAccessToken = "",
            WhatsAppApiVersion = "v21.0"
        });

        Assert.Equal("smtp2.example.test", updated.EmailHost);
        Assert.False(updated.EmailUseSsl);
        Assert.True(updated.HasEmailPassword);
        Assert.True(updated.HasWhatsAppAccessToken);
        Assert.DoesNotContain("smtp-secret-value", JsonSerializer.Serialize(updated));
        Assert.DoesNotContain("wa-secret-value", JsonSerializer.Serialize(updated));

        var stored = await harness.Db.DocumentDeliverySettings.SingleAsync();
        Assert.Equal("smtp-secret-value", stored.EmailPassword);
        Assert.Equal("wa-secret-value", stored.WhatsAppAccessToken);

        var clearedEmail = await service.SaveAsync(new SaveDeliverySettingsRequest
        {
            EmailEnabled = false,
            EmailHost = "smtp2.example.test",
            EmailPort = 587,
            EmailFromAddress = "sales@example.test",
            EmailFromName = "Acme Sales",
            ClearEmailPassword = true,
            WhatsAppEnabled = true,
            WhatsAppPhoneNumberId = "2234567890",
            WhatsAppAccessToken = "",
            WhatsAppApiVersion = "v21.0"
        });

        Assert.False(clearedEmail.HasEmailPassword);
        Assert.True(clearedEmail.HasWhatsAppAccessToken);

        var clearedAll = await service.SaveAsync(new SaveDeliverySettingsRequest
        {
            EmailEnabled = false,
            EmailPort = 587,
            ClearEmailPassword = true,
            WhatsAppEnabled = false,
            ClearWhatsAppAccessToken = true
        });

        Assert.False(clearedAll.HasEmailPassword);
        Assert.False(clearedAll.HasWhatsAppAccessToken);
        Assert.Equal("no-reply@multiterp.local", clearedAll.EmailFromAddress);
    }

    [Fact]
    public async Task Save_rejects_enabled_providers_without_required_secrets()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.AddUser(userId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");
        await harness.Db.SaveChangesAsync();

        var service = new DeliverySettingsService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(DateTime.UtcNow));

        var emailError = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.SaveAsync(new SaveDeliverySettingsRequest
            {
                EmailEnabled = true,
                EmailHost = "smtp.example.test",
                EmailPort = 587,
                EmailUserName = "apikey",
                EmailFromAddress = "sales@example.test"
            }));
        Assert.Contains("SMTP password", emailError.Message);

        var whatsAppError = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.SaveAsync(new SaveDeliverySettingsRequest
            {
                WhatsAppEnabled = true,
                WhatsAppPhoneNumberId = "1234567890"
            }));
        Assert.Contains("WhatsApp access token", whatsAppError.Message);

        Assert.Empty(await harness.Db.DocumentDeliverySettings.ToListAsync());
    }

    [Fact]
    public async Task Settings_are_tenant_scoped_and_host_users_are_forbidden()
    {
        await using var harness = new TestHarness();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var userA = Guid.NewGuid();
        harness.AddTenant(tenantA, "alpha");
        harness.AddTenant(tenantB, "beta");
        harness.AddUser(userA, tenantA, isHost: false);
        await harness.Db.SaveChangesAsync();

        var serviceA = new DeliverySettingsService(
            harness.Db,
            new FakeCurrentUser(userA, tenantA),
            new FixedClock(DateTime.UtcNow));
        harness.TenantContext.SetTenant(tenantA, "alpha");

        await serviceA.SaveAsync(new SaveDeliverySettingsRequest
        {
            EmailEnabled = false,
            EmailHost = "alpha-smtp.example.test",
            EmailPort = 587,
            EmailFromAddress = "alpha@example.test",
            EmailFromName = "Alpha"
        });

        harness.TenantContext.SetTenant(tenantB, "beta");
        var serviceB = new DeliverySettingsService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), tenantB),
            new FixedClock(DateTime.UtcNow));
        var settingsB = await serviceB.GetAsync();

        Assert.Equal(string.Empty, settingsB.EmailHost);
        Assert.False(settingsB.EmailEnabled);

        var hostService = new DeliverySettingsService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), null),
            new FixedClock(DateTime.UtcNow));
        await Assert.ThrowsAsync<ForbiddenException>(() => hostService.GetAsync());
    }

    [Fact]
    public async Task Delivery_uses_saved_tenant_settings_over_configuration()
    {
        var tempDir = Path.Combine(
            Path.GetTempPath(),
            "multiterp-delivery-settings-" + Guid.NewGuid().ToString("N"));

        try
        {
            await using var harness = new TestHarness();
            var tenantA = Guid.NewGuid();
            var tenantB = Guid.NewGuid();
            var userA = Guid.NewGuid();
            harness.AddTenant(tenantA, "alpha");
            harness.AddTenant(tenantB, "beta");
            harness.AddUser(userA, tenantA, isHost: false);
            harness.TenantContext.SetTenant(tenantA, "alpha");

            // Configuration would use a bogus SMTP host and WhatsApp endpoint.
            // Saved tenant settings disable both, so no network call happens.
            harness.Db.DocumentDeliverySettings.AddRange(
                new DocumentDeliverySettings
                {
                    TenantId = tenantA,
                    EmailEnabled = false,
                    EmailHost = "smtp.disabled.example.test",
                    EmailPort = 587,
                    EmailFromAddress = "saved@alpha.example.test",
                    EmailFromName = "Alpha Saved",
                    WhatsAppEnabled = false,
                    WhatsAppPhoneNumberId = "saved-phone",
                    WhatsAppAccessToken = "saved-token",
                    WhatsAppApiVersion = "v20.0"
                },
                new DocumentDeliverySettings
                {
                    TenantId = tenantB,
                    EmailEnabled = false,
                    EmailHost = "smtp.disabled.example.test",
                    EmailPort = 587,
                    EmailFromAddress = "saved@beta.example.test",
                    EmailFromName = "Beta Saved",
                    WhatsAppEnabled = false,
                    WhatsAppApiVersion = "v20.0"
                });
            await harness.Db.SaveChangesAsync();

            harness.TenantContext.SetTenant(tenantA, "alpha");

            var configuration = new TestConfiguration(new Dictionary<string, string?>
            {
                ["DocumentDelivery:OutboxPath"] = tempDir,
                ["DocumentDelivery:Email:Host"] = "smtp.invalid.example.test",
                ["DocumentDelivery:Email:Port"] = "2525",
                ["DocumentDelivery:Email:FromAddress"] = "config@example.test",
                ["DocumentDelivery:Email:FromName"] = "Config Sender",
                ["DocumentDelivery:WhatsApp:PhoneNumberId"] = "config-phone",
                ["DocumentDelivery:WhatsApp:AccessToken"] = "config-token"
            });

            var delivery = new SalesDocumentDeliveryService(
                configuration,
                harness.Db,
                new FakeCurrentUser(userA, tenantA));

            var pdf = Encoding.ASCII.GetBytes("%PDF-1.4\nsample\n%%EOF");
            var email = await delivery.SendAsync(
                SampleDocument(),
                SalesDocumentChannel.Email,
                "buyer@contoso.example",
                "Please review.",
                pdf);

            Assert.True(email.Delivered);
            Assert.NotNull(email.OutboxFile);
            Assert.True(File.Exists(Path.Combine(tempDir, email.OutboxFile!)));
            var eml = await File.ReadAllTextAsync(Path.Combine(tempDir, email.OutboxFile!));
            Assert.Contains("\"Alpha Saved\" <saved@alpha.example.test>", eml);

            var whatsapp = await delivery.SendAsync(
                SampleDocument(),
                SalesDocumentChannel.WhatsApp,
                "+1 555 0100",
                "Review this.",
                pdf);

            Assert.False(whatsapp.Delivered);
            Assert.True(whatsapp.ManualAction);
            Assert.StartsWith("https://wa.me/15550100?text=", whatsapp.ShareUrl);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static SalesDocumentDto SampleDocument() => new(
        Guid.NewGuid(),
        SalesDocumentType.Proposal,
        "Proposal",
        "PROP-2026-0200",
        "Delivery settings proposal",
        SalesDocumentStatus.Draft,
        "Draft",
        "muted",
        "Acme Lead",
        "Contoso",
        "buyer@contoso.example",
        "+1 555 0100",
        "100 Market Street",
        null,
        new DateTime(2026, 12, 17),
        new DateTime(2026, 12, 31),
        "USD",
        null,
        null,
        0m,
        0m,
        1000m,
        0m,
        1000m,
        null,
        null,
        null,
        null,
        "Seller One",
        new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc),
        [new SalesDocumentItemDto(Guid.NewGuid(), 1, "Implementation", 1m, 1000m, 1000m)]);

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

    private sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }

    private sealed class TestConfiguration : IConfiguration
    {
        private readonly Dictionary<string, string?> _values;

        public TestConfiguration(Dictionary<string, string?> values)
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

        public IConfigurationSection GetSection(string key) =>
            new TestConfigurationSection(this, key);
    }

    private sealed class TestConfigurationSection(IConfiguration root, string path) : IConfigurationSection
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
            new TestConfigurationSection(root, path + ":" + key);
    }
}
