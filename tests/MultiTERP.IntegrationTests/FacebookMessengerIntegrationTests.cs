using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Domain.Automation.Entities;
using MultiTERP.Infrastructure.Persistence;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class FacebookMessengerIntegrationTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public FacebookMessengerIntegrationTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Tenant_admin_sees_messenger_page_connections_endpoint_and_global_widget()
    {
        using var client = _factory.CreateClient();
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var page = await client.GetAsync("/Automation/FacebookMessenger");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync();
        Assert.Contains("id=\"facebookMessengerWidget\"", html);
        Assert.Contains("id=\"fmFab\"", html);
        Assert.Contains("data-fm-app", html);
        Assert.Contains("Manage Facebook Pages", html);
        Assert.Contains("id=\"fmConnectionsModal\"", html);
        Assert.Contains("FacebookMessenger.js", html);

        var connectionsResponse = await client.GetAsync("/Automation/FacebookMessenger/Connections");
        Assert.Equal(HttpStatusCode.OK, connectionsResponse.StatusCode);
        using var json = JsonDocument.Parse(await connectionsResponse.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Array, json.RootElement.GetProperty("connections").ValueKind);
        Assert.Contains(
            "/api/automation/facebook/webhook",
            json.RootElement.GetProperty("webhookUrl").GetString() ?? string.Empty);

        var conversationsResponse = await client.GetAsync("/Automation/FacebookMessenger/Conversations");
        Assert.Equal(HttpStatusCode.OK, conversationsResponse.StatusCode);

        // The baseline tenant user has read-only access: the inbox opens but sending is disabled.
        using var noSheetClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(noSheetClient, "/Account/Login");
        await PostLoginAsync(noSheetClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");
        var userPage = await noSheetClient.GetAsync("/Automation/FacebookMessenger");
        Assert.Equal(HttpStatusCode.OK, userPage.StatusCode);
        var userHtml = await userPage.Content.ReadAsStringAsync();
        Assert.Contains("data-fm-can-update=\"false\"", userHtml);
    }

    [Fact]
    public async Task Host_user_does_not_receive_the_tenant_messenger_widget()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, token, "host@multiterp.local", "Host@12345", tenantSlug: null);

        var home = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, home.StatusCode);
        var html = await home.Content.ReadAsStringAsync();
        Assert.DoesNotContain("facebookMessengerWidget", html);
        Assert.DoesNotContain("fm-fab", html);

        var response = await client.GetAsync("/Automation/FacebookMessenger");
        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Facebook_webhook_verifies_signature_and_ingests_messages_into_the_tenant_inbox()
    {
        const string pageId = "integration-page-1";
        const string verifyToken = "integration_verify_token";
        const string appSecret = "integration-app-secret";

        var acmeTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var exists = await db.AutomationFacebookConnections
                .IgnoreQueryFilters()
                .AnyAsync(x => x.PageId == pageId);
            if (!exists)
            {
                db.AutomationFacebookConnections.Add(new AutomationFacebookConnection
                {
                    TenantId = acmeTenantId,
                    PageId = pageId,
                    PageName = "Integration Facebook Page",
                    PageAccessToken = null,
                    AppSecret = appSecret,
                    WebhookVerifyToken = verifyToken,
                    IsEnabled = true,
                    ConnectedAtUtc = DateTime.UtcNow,
                    CreationTime = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
            }
        }

        using var anonymous = _factory.CreateClient();

        // GET verification handshake.
        var verifyUrl =
            $"/api/automation/facebook/webhook?hub.mode=subscribe&hub.verify_token={verifyToken}&hub.challenge=challenge-987";
        var verify = await anonymous.GetAsync(verifyUrl);
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        Assert.Equal("challenge-987", await verify.Content.ReadAsStringAsync());

        var invalidVerify = await anonymous.GetAsync(
            "/api/automation/facebook/webhook?hub.mode=subscribe&hub.verify_token=wrong&hub.challenge=x");
        Assert.Equal(HttpStatusCode.Forbidden, invalidVerify.StatusCode);

        var body = JsonSerializer.Serialize(new
        {
            @object = "page",
            entry = new object[]
            {
                new
                {
                    id = pageId,
                    time = 1765965600000,
                    messaging = new object[]
                    {
                        new
                        {
                            sender = new { id = "psid-integration-1" },
                            recipient = new { id = pageId },
                            timestamp = 1765965600000,
                            message = new
                            {
                                mid = "mid-integration-1",
                                text = "Hi from integration"
                            }
                        }
                    }
                }
            }
        });

        using var badRequest = new HttpRequestMessage(HttpMethod.Post, "/api/automation/facebook/webhook")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        badRequest.Headers.Add("X-Hub-Signature-256", "sha256=" + new string('0', 64));
        var rejected = await anonymous.SendAsync(badRequest);
        Assert.Equal(HttpStatusCode.Forbidden, rejected.StatusCode);

        using var goodRequest = new HttpRequestMessage(HttpMethod.Post, "/api/automation/facebook/webhook")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        goodRequest.Headers.Add("X-Hub-Signature-256", Sign(appSecret, body));
        var accepted = await anonymous.SendAsync(goodRequest);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);

        // An authenticated Acme admin sees the ingested conversation and message.
        using var acmeClient = _factory.CreateClient();
        var acmeToken = await GetAntiforgeryTokenAsync(acmeClient, "/Account/Login");
        await PostLoginAsync(acmeClient, acmeToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var connectionsJson = await acmeClient.GetStringAsync("/Automation/FacebookMessenger/Connections");
        Assert.Contains("Integration Facebook Page", connectionsJson);
        Assert.DoesNotContain(appSecret, connectionsJson);

        var conversationsJson = await acmeClient.GetStringAsync("/Automation/FacebookMessenger/Conversations");
        using var conversationsDoc = JsonDocument.Parse(conversationsJson);
        Guid conversationId = default;
        foreach (var item in conversationsDoc.RootElement.GetProperty("conversations").EnumerateArray())
        {
            if (item.GetProperty("participantId").GetString() == "psid-integration-1")
            {
                conversationId = item.GetProperty("id").GetGuid();
                Assert.Equal("Hi from integration", item.GetProperty("lastMessagePreview").GetString());
                Assert.Equal(1, item.GetProperty("unreadCount").GetInt32());
                break;
            }
        }
        Assert.NotEqual(Guid.Empty, conversationId);

        var messagesJson = await acmeClient.GetStringAsync(
            $"/Automation/FacebookMessenger/Messages?conversationId={conversationId}&take=20");
        Assert.Contains("Hi from integration", messagesJson);
        Assert.Contains("Received", messagesJson);

        // Another tenant cannot see the Acme conversation.
        using var globexClient = _factory.CreateClient();
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        var globexJson = await globexClient.GetStringAsync("/Automation/FacebookMessenger/Conversations");
        Assert.DoesNotContain("psid-integration-1", globexJson);
    }

    private static string Sign(string secret, string body)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return "sha256=" + Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
    }

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var match = Regex.Match(
            html,
            "__RequestVerificationToken.*?value=\"([^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        Assert.True(match.Success, "Antiforgery token was not rendered on the login page.");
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
