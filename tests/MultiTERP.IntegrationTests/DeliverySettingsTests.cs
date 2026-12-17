using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class DeliverySettingsTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public DeliverySettingsTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Tenant_admin_can_open_and_save_delivery_settings_without_secret_leak()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var page = await client.GetAsync("/Administration/DeliverySettings");
        var pageHtml = await page.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("id=\"DeliverySettingsPage\"", pageHtml);
        Assert.Contains("DeliverySettings.js", pageHtml);
        Assert.Contains("href=\"/Administration/DeliverySettings\"", pageHtml);

        using (var initial = JsonDocument.Parse(
                   await client.GetStringAsync("/Administration/DeliverySettings/Settings")))
        {
            Assert.False(initial.RootElement.GetProperty("emailEnabled").GetBoolean());
            Assert.False(initial.RootElement.GetProperty("hasEmailPassword").GetBoolean());
            Assert.False(initial.RootElement.GetProperty("hasWhatsAppAccessToken").GetBoolean());
            Assert.Equal(587, initial.RootElement.GetProperty("emailPort").GetInt32());
        }

        var token = await GetAntiforgeryTokenAsync(client, "/Administration/DeliverySettings");

        var save = await client.PostAsync(
            "/Administration/DeliverySettings/Save",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmailEnabled"] = "true",
                ["EmailHost"] = "smtp.acme.example.test",
                ["EmailPort"] = "587",
                ["EmailUseSsl"] = "true",
                ["EmailUserName"] = "apikey",
                ["EmailPassword"] = "smtp-integration-secret",
                ["EmailFromAddress"] = "sales@acme.example.test",
                ["EmailFromName"] = "Acme Sales",
                ["WhatsAppEnabled"] = "true",
                ["WhatsAppPhoneNumberId"] = "987654321",
                ["WhatsAppAccessToken"] = "wa-integration-secret",
                ["WhatsAppApiVersion"] = "v20.0",
                ["__RequestVerificationToken"] = token
            }));

        var saveBody = await save.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);
        Assert.DoesNotContain("smtp-integration-secret", saveBody);
        Assert.DoesNotContain("wa-integration-secret", saveBody);

        using (var saved = JsonDocument.Parse(saveBody))
        {
            Assert.True(saved.RootElement.GetProperty("success").GetBoolean());
            var settings = saved.RootElement.GetProperty("settings");
            Assert.True(settings.GetProperty("emailEnabled").GetBoolean());
            Assert.Equal("smtp.acme.example.test", settings.GetProperty("emailHost").GetString());
            Assert.True(settings.GetProperty("hasEmailPassword").GetBoolean());
            Assert.True(settings.GetProperty("hasWhatsAppAccessToken").GetBoolean());
        }

        var settingsBody = await client.GetStringAsync("/Administration/DeliverySettings/Settings");
        Assert.DoesNotContain("smtp-integration-secret", settingsBody);
        Assert.DoesNotContain("wa-integration-secret", settingsBody);
        using (var loaded = JsonDocument.Parse(settingsBody))
        {
            Assert.True(loaded.RootElement.GetProperty("hasEmailPassword").GetBoolean());
            Assert.True(loaded.RootElement.GetProperty("hasWhatsAppAccessToken").GetBoolean());
            Assert.Equal("Acme Sales", loaded.RootElement.GetProperty("emailFromName").GetString());
        }

        // Leaving secrets blank keeps the stored values while other fields update.
        var update = await client.PostAsync(
            "/Administration/DeliverySettings/Save",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmailEnabled"] = "true",
                ["EmailHost"] = "smtp2.acme.example.test",
                ["EmailPort"] = "465",
                ["EmailUseSsl"] = "false",
                ["EmailUserName"] = "apikey",
                ["EmailPassword"] = "",
                ["EmailFromAddress"] = "billing@acme.example.test",
                ["EmailFromName"] = "Acme Billing",
                ["WhatsAppEnabled"] = "true",
                ["WhatsAppPhoneNumberId"] = "987654321",
                ["WhatsAppAccessToken"] = "",
                ["WhatsAppApiVersion"] = "v21.0",
                ["__RequestVerificationToken"] = token
            }));

        var updateBody = await update.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        using (var updated = JsonDocument.Parse(updateBody))
        {
            var settings = updated.RootElement.GetProperty("settings");
            Assert.Equal("smtp2.acme.example.test", settings.GetProperty("emailHost").GetString());
            Assert.Equal(465, settings.GetProperty("emailPort").GetInt32());
            Assert.False(settings.GetProperty("emailUseSsl").GetBoolean());
            Assert.True(settings.GetProperty("hasEmailPassword").GetBoolean());
            Assert.True(settings.GetProperty("hasWhatsAppAccessToken").GetBoolean());
        }
        Assert.DoesNotContain("smtp-integration-secret", updateBody);
        Assert.DoesNotContain("wa-integration-secret", updateBody);

        var clear = await client.PostAsync(
            "/Administration/DeliverySettings/Save",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmailEnabled"] = "false",
                ["EmailHost"] = "smtp2.acme.example.test",
                ["EmailPort"] = "465",
                ["EmailUserName"] = "apikey",
                ["EmailPassword"] = "",
                ["ClearEmailPassword"] = "true",
                ["EmailFromAddress"] = "billing@acme.example.test",
                ["EmailFromName"] = "Acme Billing",
                ["WhatsAppEnabled"] = "false",
                ["WhatsAppPhoneNumberId"] = "987654321",
                ["ClearWhatsAppAccessToken"] = "true",
                ["WhatsAppApiVersion"] = "v21.0",
                ["__RequestVerificationToken"] = token
            }));

        var clearBody = await clear.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, clear.StatusCode);
        using (var cleared = JsonDocument.Parse(clearBody))
        {
            var settings = cleared.RootElement.GetProperty("settings");
            Assert.False(settings.GetProperty("hasEmailPassword").GetBoolean());
            Assert.False(settings.GetProperty("hasWhatsAppAccessToken").GetBoolean());
        }
    }

    [Fact]
    public async Task Save_validates_enabled_provider_fields()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var token = await GetAntiforgeryTokenAsync(client, "/Administration/DeliverySettings");
        var invalid = await client.PostAsync(
            "/Administration/DeliverySettings/Save",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmailEnabled"] = "true",
                ["EmailHost"] = "",
                ["EmailPort"] = "0",
                ["WhatsAppEnabled"] = "true",
                ["WhatsAppPhoneNumberId"] = "",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var body = await invalid.Content.ReadAsStringAsync();
        using var parsed = JsonDocument.Parse(body);
        Assert.False(parsed.RootElement.GetProperty("success").GetBoolean());
        Assert.True(parsed.RootElement.GetProperty("errors").TryGetProperty("EmailHost", out _));
        Assert.True(parsed.RootElement.GetProperty("errors").TryGetProperty("EmailPort", out _));
    }

    [Fact]
    public async Task Delivery_settings_are_isolated_per_tenant_and_blocked_for_standard_users()
    {
        using var acmeClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var acmeLoginToken = await GetAntiforgeryTokenAsync(acmeClient, "/Account/Login");
        await PostLoginAsync(acmeClient, acmeLoginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var acmeToken = await GetAntiforgeryTokenAsync(acmeClient, "/Administration/DeliverySettings");
        var save = await acmeClient.PostAsync(
            "/Administration/DeliverySettings/Save",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmailEnabled"] = "false",
                ["EmailHost"] = "only-acme.example.test",
                ["EmailPort"] = "587",
                ["EmailFromAddress"] = "acme@example.test",
                ["EmailFromName"] = "Acme",
                ["__RequestVerificationToken"] = acmeToken
            }));
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexLoginToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexLoginToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        using (var globexSettings = JsonDocument.Parse(
                   await globexClient.GetStringAsync("/Administration/DeliverySettings/Settings")))
        {
            Assert.Equal(
                string.Empty,
                globexSettings.RootElement.GetProperty("emailHost").GetString());
            Assert.False(globexSettings.RootElement.GetProperty("hasEmailPassword").GetBoolean());
        }

        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var deniedPage = await userClient.GetAsync("/Administration/DeliverySettings");
        Assert.Equal(HttpStatusCode.Redirect, deniedPage.StatusCode);
        Assert.Contains("AccessDenied", deniedPage.Headers.Location?.OriginalString ?? string.Empty);

        var deniedSettings = await userClient.GetAsync("/Administration/DeliverySettings/Settings");
        Assert.Equal(HttpStatusCode.Redirect, deniedSettings.StatusCode);
        Assert.Contains("AccessDenied", deniedSettings.Headers.Location?.OriginalString ?? string.Empty);
    }

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var match = Regex.Match(
            html,
            "__RequestVerificationToken.*?value=\"([^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        Assert.True(match.Success, $"Antiforgery token was not rendered on {url}.");
        return match.Groups[1].Value;
    }

    private static async Task<HttpResponseMessage> PostLoginAsync(
        HttpClient client,
        string token,
        string email,
        string password,
        string? tenantSlug)
    {
        var form = new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["TenantSlug"] = tenantSlug ?? string.Empty,
            ["RememberMe"] = "true",
            ["ReturnUrl"] = string.Empty,
            ["__RequestVerificationToken"] = token
        };

        return await client.PostAsync("/Account/Login", new FormUrlEncodedContent(form));
    }
}
