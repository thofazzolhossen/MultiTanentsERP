using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class SalesDocumentsTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public SalesDocumentsTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Tenant_admin_can_open_proposals_and_quotations_and_sees_seeded_documents()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var proposalsPage = await client.GetAsync("/CRM/Proposals");
        var proposalsHtml = await proposalsPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, proposalsPage.StatusCode);
        Assert.Contains("id=\"SalesDocumentsPage\"", proposalsHtml);
        Assert.Contains("data-document-type=\"Proposal\"", proposalsHtml);
        Assert.Contains("data-list-url=\"/CRM/Proposals/List\"", proposalsHtml);
        Assert.Contains("SalesDocuments.js", proposalsHtml);

        var quotationsPage = await client.GetAsync("/Sales/Quotations");
        var quotationsHtml = await quotationsPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, quotationsPage.StatusCode);
        Assert.Contains("id=\"SalesDocumentsPage\"", quotationsHtml);
        Assert.Contains("data-document-type=\"Quotation\"", quotationsHtml);
        Assert.Contains("data-list-url=\"/Sales/Quotations/List\"", quotationsHtml);
        Assert.Contains("href=\"/Pages?module=Sales\"", quotationsHtml);

        var proposalsList = await client.GetStringAsync("/CRM/Proposals/List");
        Assert.Contains("PROP-", proposalsList);
        Assert.Contains("Enterprise rollout proposal", proposalsList);
        Assert.DoesNotContain("QUOT-", proposalsList);

        var quotationsList = await client.GetStringAsync("/Sales/Quotations/List");
        Assert.Contains("QUOT-", quotationsList);
        Assert.Contains("Implementation services quotation", quotationsList);
        Assert.DoesNotContain("Enterprise rollout proposal", quotationsList);

        using var proposalSummary = JsonDocument.Parse(
            await client.GetStringAsync("/CRM/Proposals/Summary"));
        Assert.True(proposalSummary.RootElement.GetProperty("documentCount").GetInt32() >= 1);
        Assert.True(proposalSummary.RootElement.GetProperty("draftCount").GetInt32() >= 1);

        using var quotationSummary = JsonDocument.Parse(
            await client.GetStringAsync("/Sales/Quotations/Summary"));
        Assert.True(quotationSummary.RootElement.GetProperty("documentCount").GetInt32() >= 1);
        Assert.True(quotationSummary.RootElement.GetProperty("sentCount").GetInt32() >= 1);
        Assert.True(quotationSummary.RootElement.GetProperty("totalValue").GetDecimal() >= 26250m);

        var leadsHtml = await client.GetStringAsync("/CRM/Leads");
        Assert.Contains("data-proposal-url=\"/CRM/Proposals?leadId=__id__\"", leadsHtml);
        Assert.Contains("data-quotation-url=\"/Sales/Quotations?leadId=__id__\"", leadsHtml);
        Assert.Contains("data-can-create-proposal=\"true\"", leadsHtml);
        Assert.Contains("data-can-create-quotation=\"true\"", leadsHtml);
    }

    [Fact]
    public async Task Tenant_admin_can_create_update_download_send_and_delete_a_quotation()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var token = await GetAntiforgeryTokenAsync(client, "/Sales/Quotations");
        var form = new Dictionary<string, string>
        {
            ["Title"] = "Managed rollout quotation",
            ["CustomerName"] = "Contoso Buyer",
            ["CompanyName"] = "Contoso",
            ["CustomerEmail"] = "buyer@contoso.example",
            ["CustomerPhone"] = "+1 555 0142",
            ["CustomerAddress"] = "100 Market Street",
            ["IssueDate"] = "2026-12-17",
            ["ValidUntil"] = "2026-12-31",
            ["Currency"] = "USD",
            ["DiscountAmount"] = "100",
            ["TaxPercent"] = "10",
            ["Notes"] = "Covers discovery and rollout.",
            ["Terms"] = "Valid for 14 days.",
            ["Status"] = "Draft",
            ["Items[0].Description"] = "Implementation",
            ["Items[0].Quantity"] = "2",
            ["Items[0].UnitPrice"] = "1000",
            ["Items[1].Description"] = "Training",
            ["Items[1].Quantity"] = "1",
            ["Items[1].UnitPrice"] = "500",
            ["__RequestVerificationToken"] = token
        };

        var create = await client.PostAsync("/Sales/Quotations/Create", new FormUrlEncodedContent(form));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var created = createJson.RootElement.GetProperty("data");
        var id = created.GetProperty("id").GetGuid();
        var documentNumber = created.GetProperty("documentNumber").GetString() ?? string.Empty;
        Assert.Matches(new Regex(@"^QUOT-\d{4}-\d{4}$"), documentNumber);
        Assert.Equal(2500m, created.GetProperty("subtotal").GetDecimal());
        Assert.Equal(100m, created.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(240m, created.GetProperty("taxAmount").GetDecimal());
        Assert.Equal(2640m, created.GetProperty("total").GetDecimal());
        Assert.Equal(2, created.GetProperty("items").GetArrayLength());

        var list = await client.GetStringAsync("/Sales/Quotations/List");
        Assert.Contains(documentNumber, list);
        Assert.Contains("Managed rollout quotation", list);

        var get = await client.GetStringAsync($"/Sales/Quotations/Get/{id}");
        Assert.Contains("\"id\":\"" + id + "\"", get);

        var download = await client.GetAsync($"/Sales/Quotations/DownloadPdf/{id}");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("application/pdf", download.Content.Headers.ContentType?.MediaType);
        Assert.Contains(
            documentNumber,
            download.Content.Headers.ContentDisposition?.FileName ?? string.Empty);
        var pdf = await download.Content.ReadAsByteArrayAsync();
        Assert.True(pdf.Length > 1000);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));

        form["Title"] = "Managed rollout quotation revised";
        form["Items[0].Quantity"] = "3";
        form["DiscountAmount"] = "50";
        form["TaxPercent"] = "5";
        var update = await client.PostAsync(
            $"/Sales/Quotations/Update/{id}",
            new FormUrlEncodedContent(form));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        using var updatedJson = JsonDocument.Parse(
            await client.GetStringAsync($"/Sales/Quotations/Get/{id}"));
        Assert.Equal("Managed rollout quotation revised", updatedJson.RootElement.GetProperty("title").GetString());
        Assert.Equal(3500m, updatedJson.RootElement.GetProperty("subtotal").GetDecimal());
        Assert.Equal(50m, updatedJson.RootElement.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(172.5m, updatedJson.RootElement.GetProperty("taxAmount").GetDecimal());
        Assert.Equal(3622.5m, updatedJson.RootElement.GetProperty("total").GetDecimal());

        var sendEmail = await client.PostAsync(
            $"/Sales/Quotations/Send/{id}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Channel"] = "Email",
                ["Recipient"] = "buyer@contoso.example",
                ["Message"] = "Please review the attached quotation.",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, sendEmail.StatusCode);

        using var emailJson = JsonDocument.Parse(await sendEmail.Content.ReadAsStringAsync());
        Assert.True(emailJson.RootElement.GetProperty("success").GetBoolean());
        Assert.True(emailJson.RootElement.GetProperty("delivered").GetBoolean());
        Assert.False(emailJson.RootElement.GetProperty("manualAction").GetBoolean());
        Assert.Equal("Email", emailJson.RootElement.GetProperty("data").GetProperty("channelLabel").GetString());

        using var sentJson = JsonDocument.Parse(
            await client.GetStringAsync($"/Sales/Quotations/Get/{id}"));
        Assert.Equal("Sent", sentJson.RootElement.GetProperty("statusLabel").GetString());
        Assert.Equal("Email", sentJson.RootElement.GetProperty("channelLabel").GetString());
        Assert.Equal("buyer@contoso.example", sentJson.RootElement.GetProperty("sentTo").GetString());

        var sendWhatsApp = await client.PostAsync(
            $"/Sales/Quotations/Send/{id}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Channel"] = "WhatsApp",
                ["Recipient"] = "+1 555 0142",
                ["Message"] = "Quotation attached.",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, sendWhatsApp.StatusCode);

        using var whatsappJson = JsonDocument.Parse(await sendWhatsApp.Content.ReadAsStringAsync());
        Assert.True(whatsappJson.RootElement.GetProperty("success").GetBoolean());
        Assert.False(whatsappJson.RootElement.GetProperty("delivered").GetBoolean());
        Assert.True(whatsappJson.RootElement.GetProperty("manualAction").GetBoolean());
        Assert.StartsWith(
            "https://wa.me/15550142?text=",
            whatsappJson.RootElement.GetProperty("data").GetProperty("shareUrl").GetString());

        var delete = await client.PostAsync(
            $"/Sales/Quotations/Delete/{id}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);

        list = await client.GetStringAsync("/Sales/Quotations/List");
        Assert.DoesNotContain("Managed rollout quotation revised", list);

        var missing = await client.GetAsync($"/Sales/Quotations/Get/{id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Create_validation_and_tenant_isolation_apply_to_proposals_and_quotations()
    {
        using var acmeClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var acmeLogin = await GetAntiforgeryTokenAsync(acmeClient, "/Account/Login");
        await PostLoginAsync(acmeClient, acmeLogin, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var token = await GetAntiforgeryTokenAsync(acmeClient, "/CRM/Proposals");

        var invalid = await acmeClient.PostAsync(
            "/CRM/Proposals/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Title"] = "Incomplete proposal",
                ["CustomerName"] = "No Lines",
                ["IssueDate"] = "2026-12-17",
                ["Currency"] = "USD",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        using var invalidJson = JsonDocument.Parse(await invalid.Content.ReadAsStringAsync());
        Assert.False(invalidJson.RootElement.GetProperty("success").GetBoolean());
        Assert.True(invalidJson.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Items", out _));

        var create = await acmeClient.PostAsync(
            "/CRM/Proposals/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Title"] = "Northwind enterprise proposal",
                ["CustomerName"] = "Northwind Buyer",
                ["CompanyName"] = "Northwind Traders",
                ["CustomerEmail"] = "buyer@northwind.example",
                ["IssueDate"] = "2026-12-17",
                ["ValidUntil"] = "2026-12-31",
                ["Currency"] = "USD",
                ["DiscountAmount"] = "0",
                ["TaxPercent"] = "0",
                ["Items[0].Description"] = "Discovery workshop",
                ["Items[0].Quantity"] = "1",
                ["Items[0].UnitPrice"] = "7500",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var proposalId = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        var proposalNumber = createJson.RootElement.GetProperty("data").GetProperty("documentNumber").GetString();
        Assert.Matches(new Regex(@"^PROP-\d{4}-\d{4}$"), proposalNumber ?? string.Empty);
        Assert.Equal(7500m, createJson.RootElement.GetProperty("data").GetProperty("total").GetDecimal());

        var acmeProposals = await acmeClient.GetStringAsync("/CRM/Proposals/List");
        Assert.Contains(proposalNumber!, acmeProposals);
        Assert.Contains("Northwind enterprise proposal", acmeProposals);

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexLogin = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexLogin, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        var globexProposals = await globexClient.GetStringAsync("/CRM/Proposals/List");
        Assert.DoesNotContain("Northwind enterprise proposal", globexProposals);
        Assert.DoesNotContain(proposalNumber!, globexProposals);

        var globexQuotations = await globexClient.GetStringAsync("/Sales/Quotations/List");
        Assert.Contains("Annual support quotation", globexQuotations);
        Assert.DoesNotContain("Implementation services quotation", globexQuotations);

        var acmeQuotations = await acmeClient.GetStringAsync("/Sales/Quotations/List");
        Assert.Contains("Implementation services quotation", acmeQuotations);
        Assert.DoesNotContain("Annual support quotation", acmeQuotations);

        var crossTenantGet = await globexClient.GetAsync($"/CRM/Proposals/Get/{proposalId}");
        Assert.Equal(HttpStatusCode.NotFound, crossTenantGet.StatusCode);

        var crossTenantDownload = await globexClient.GetAsync(
            $"/CRM/Proposals/DownloadPdf/{proposalId}");
        Assert.Equal(HttpStatusCode.NotFound, crossTenantDownload.StatusCode);

        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/CRM/Proposals");
        var crossTenantDelete = await globexClient.PostAsync(
            $"/CRM/Proposals/Delete/{proposalId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = globexToken
            }));
        Assert.Equal(HttpStatusCode.NotFound, crossTenantDelete.StatusCode);
    }

    [Fact]
    public async Task Standard_tenant_user_has_read_only_access_to_sales_documents()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var quotationsPage = await client.GetAsync("/Sales/Quotations");
        Assert.Equal(HttpStatusCode.OK, quotationsPage.StatusCode);
        var quotationsHtml = await quotationsPage.Content.ReadAsStringAsync();
        Assert.Contains("href=\"/Pages?module=Sales\"", quotationsHtml);
        Assert.Contains("SalesDocumentsGrid", quotationsHtml);
        Assert.Contains("data-can-create=\"false\"", quotationsHtml);

        var proposalsPage = await client.GetAsync("/CRM/Proposals");
        Assert.Equal(HttpStatusCode.OK, proposalsPage.StatusCode);
        Assert.Contains("SalesDocumentsGrid", await proposalsPage.Content.ReadAsStringAsync());

        var leadsHtml = await client.GetStringAsync("/CRM/Leads");
        Assert.Contains("data-can-create-proposal=\"false\"", leadsHtml);
        Assert.Contains("data-can-create-quotation=\"false\"", leadsHtml);

        var token = await GetAntiforgeryTokenAsync(client, "/Sales/Quotations");
        var forbidden = await client.PostAsync(
            "/Sales/Quotations/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Title"] = "Not allowed",
                ["CustomerName"] = "Blocked",
                ["IssueDate"] = "2026-12-17",
                ["Currency"] = "USD",
                ["Items[0].Description"] = "Line",
                ["Items[0].Quantity"] = "1",
                ["Items[0].UnitPrice"] = "100",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);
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
