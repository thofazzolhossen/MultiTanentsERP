using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class SalesOrdersTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public SalesOrdersTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Tenant_admin_can_open_sales_orders_and_raise_multiple_orders_from_one_quotation()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var ordersPage = await client.GetAsync("/Sales/SalesOrders");
        var ordersHtml = await ordersPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, ordersPage.StatusCode);
        Assert.Contains("id=\"SalesOrdersPage\"", ordersHtml);
        Assert.Contains("SalesOrdersGrid", ordersHtml);
        Assert.Contains("SalesOrders.js", ordersHtml);
        Assert.Contains("data-can-create=\"true\"", ordersHtml);
        Assert.Contains("href=\"/Pages?module=Sales\"", ordersHtml);
        Assert.Contains("Implementation services quotation", ordersHtml);
        Assert.Contains("data-create-url=\"/Sales/SalesOrders/Create\"", ordersHtml);

        var quotationsHtml = await client.GetStringAsync("/Sales/Quotations");
        Assert.Contains("data-can-order=\"true\"", quotationsHtml);
        Assert.Contains("/Sales/SalesOrders?quotationId=__id__", quotationsHtml);

        using var quotationList = JsonDocument.Parse(await client.GetStringAsync("/Sales/Quotations/List"));
        var quotation = quotationList.RootElement.EnumerateArray()
            .First(item => item.GetProperty("title").GetString() == "Implementation services quotation");
        var quotationId = quotation.GetProperty("id").GetGuid();
        var quotationNumber = quotation.GetProperty("documentNumber").GetString() ?? string.Empty;

        var token = await GetAntiforgeryTokenAsync(client, "/Sales/SalesOrders");

        var firstCreate = await client.PostAsync(
            "/Sales/SalesOrders/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["QuotationId"] = quotationId.ToString(),
                ["Title"] = "Integration sales order one",
                ["CustomerName"] = "Contoso Buyer",
                ["CompanyName"] = "Contoso",
                ["CustomerEmail"] = "buyer@contoso.example",
                ["CustomerPhone"] = "+1 555 0142",
                ["CustomerAddress"] = "100 Market Street",
                ["IssueDate"] = "2026-12-17",
                ["DeliveryDate"] = "2026-12-24",
                ["Currency"] = "USD",
                ["Notes"] = "First order from the quotation",
                ["Terms"] = "Net 30",
                ["DiscountAmount"] = "100",
                ["TaxPercent"] = "10",
                ["Status"] = "1",
                ["Items[0].Description"] = "Implementation",
                ["Items[0].Quantity"] = "2",
                ["Items[0].UnitPrice"] = "1000",
                ["Items[1].Description"] = "Training",
                ["Items[1].Quantity"] = "1",
                ["Items[1].UnitPrice"] = "500",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.OK, firstCreate.StatusCode);
        using var firstJson = JsonDocument.Parse(await firstCreate.Content.ReadAsStringAsync());
        Assert.True(firstJson.RootElement.GetProperty("success").GetBoolean());
        var first = firstJson.RootElement.GetProperty("data");
        var firstId = first.GetProperty("id").GetGuid();
        var firstNumber = first.GetProperty("orderNumber").GetString() ?? string.Empty;
        Assert.Matches(new Regex(@"^SO-\d{4}-\d{4}$"), firstNumber);
        Assert.Equal(quotationId, first.GetProperty("quotationId").GetGuid());
        Assert.Equal(quotationNumber, first.GetProperty("quotationNumber").GetString());
        Assert.Equal("Confirmed", first.GetProperty("statusLabel").GetString());
        Assert.Equal(2500m, first.GetProperty("subtotal").GetDecimal());
        Assert.Equal(100m, first.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(240m, first.GetProperty("taxAmount").GetDecimal());
        Assert.Equal(2640m, first.GetProperty("total").GetDecimal());
        Assert.Equal(2, first.GetProperty("items").GetArrayLength());

        var secondCreate = await client.PostAsync(
            "/Sales/SalesOrders/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["QuotationId"] = quotationId.ToString(),
                ["Title"] = "Integration sales order two",
                ["CustomerName"] = "Contoso Buyer",
                ["CompanyName"] = "Contoso",
                ["CustomerEmail"] = "buyer@contoso.example",
                ["IssueDate"] = "2026-12-17",
                ["Currency"] = "USD",
                ["DiscountAmount"] = "0",
                ["TaxPercent"] = "0",
                ["Status"] = "0",
                ["Items[0].Description"] = "Follow-up support",
                ["Items[0].Quantity"] = "1",
                ["Items[0].UnitPrice"] = "500",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.OK, secondCreate.StatusCode);
        using var secondJson = JsonDocument.Parse(await secondCreate.Content.ReadAsStringAsync());
        var second = secondJson.RootElement.GetProperty("data");
        var secondId = second.GetProperty("id").GetGuid();
        var secondNumber = second.GetProperty("orderNumber").GetString() ?? string.Empty;
        Assert.Matches(new Regex(@"^SO-\d{4}-\d{4}$"), secondNumber);
        Assert.NotEqual(firstNumber, secondNumber);
        Assert.Equal(quotationId, second.GetProperty("quotationId").GetGuid());
        Assert.Equal(quotationNumber, second.GetProperty("quotationNumber").GetString());
        Assert.Equal("Draft", second.GetProperty("statusLabel").GetString());
        Assert.Equal(500m, second.GetProperty("total").GetDecimal());

        var orderList = await client.GetStringAsync("/Sales/SalesOrders/List");
        Assert.Contains(firstNumber, orderList);
        Assert.Contains("Integration sales order one", orderList);
        Assert.Contains(secondNumber, orderList);
        Assert.Contains("Integration sales order two", orderList);

        using var loaded = JsonDocument.Parse(await client.GetStringAsync($"/Sales/SalesOrders/Get/{firstId}"));
        Assert.Equal(2640m, loaded.RootElement.GetProperty("remainingAmount").GetDecimal());
        Assert.Equal(0, loaded.RootElement.GetProperty("invoices").GetArrayLength());
        Assert.Equal(2m, loaded.RootElement.GetProperty("items")[0].GetProperty("remainingQuantity").GetDecimal());

        using var summary = JsonDocument.Parse(await client.GetStringAsync("/Sales/SalesOrders/Summary"));
        Assert.True(summary.RootElement.GetProperty("orderCount").GetInt32() >= 2);
        Assert.True(summary.RootElement.GetProperty("draftCount").GetInt32() >= 1);
        Assert.True(summary.RootElement.GetProperty("confirmedCount").GetInt32() >= 1);
        Assert.True(summary.RootElement.GetProperty("totalValue").GetDecimal() >= 3140m);

        var update = await client.PostAsync(
            $"/Sales/SalesOrders/Update/{secondId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["QuotationId"] = quotationId.ToString(),
                ["Title"] = "Integration sales order two revised",
                ["CustomerName"] = "Contoso Buyer",
                ["CompanyName"] = "Contoso",
                ["CustomerEmail"] = "buyer@contoso.example",
                ["IssueDate"] = "2026-12-17",
                ["Currency"] = "USD",
                ["DiscountAmount"] = "0",
                ["TaxPercent"] = "10",
                ["Status"] = "1",
                ["Items[0].Description"] = "Follow-up support",
                ["Items[0].Quantity"] = "2",
                ["Items[0].UnitPrice"] = "750",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        using var updated = JsonDocument.Parse(await client.GetStringAsync($"/Sales/SalesOrders/Get/{secondId}"));
        Assert.Equal("Integration sales order two revised", updated.RootElement.GetProperty("title").GetString());
        Assert.Equal("Confirmed", updated.RootElement.GetProperty("statusLabel").GetString());
        Assert.Equal(1500m, updated.RootElement.GetProperty("subtotal").GetDecimal());
        Assert.Equal(150m, updated.RootElement.GetProperty("taxAmount").GetDecimal());
        Assert.Equal(1650m, updated.RootElement.GetProperty("total").GetDecimal());

        var delete = await client.PostAsync(
            $"/Sales/SalesOrders/Delete/{secondId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        var missing = await client.GetAsync($"/Sales/SalesOrders/Get/{secondId}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var invalidCreate = await client.PostAsync(
            "/Sales/SalesOrders/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Title"] = "",
                ["CustomerName"] = "",
                ["IssueDate"] = "2026-12-17",
                ["Currency"] = "USD",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, invalidCreate.StatusCode);
        using var invalidJson = JsonDocument.Parse(await invalidCreate.Content.ReadAsStringAsync());
        Assert.False(invalidJson.RootElement.GetProperty("success").GetBoolean());
        Assert.True(invalidJson.RootElement.GetProperty("errors").TryGetProperty("Items", out _));
    }

    [Fact]
    public async Task Partial_and_full_invoices_are_tenant_scoped_and_respect_permissions()
    {
        using var acmeClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var acmeLogin = await GetAntiforgeryTokenAsync(acmeClient, "/Account/Login");
        await PostLoginAsync(acmeClient, acmeLogin, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var token = await GetAntiforgeryTokenAsync(acmeClient, "/Sales/SalesOrders");
        var create = await acmeClient.PostAsync(
            "/Sales/SalesOrders/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Title"] = "Integration invoice order",
                ["CustomerName"] = "Invoice Buyer",
                ["CompanyName"] = "Contoso",
                ["CustomerEmail"] = "buyer@contoso.example",
                ["IssueDate"] = "2026-12-17",
                ["Currency"] = "USD",
                ["DiscountAmount"] = "50",
                ["TaxPercent"] = "10",
                ["Status"] = "1",
                ["Items[0].Description"] = "Implementation",
                ["Items[0].Quantity"] = "4",
                ["Items[0].UnitPrice"] = "100",
                ["Items[1].Description"] = "Training",
                ["Items[1].Quantity"] = "2",
                ["Items[1].UnitPrice"] = "50",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var order = createJson.RootElement.GetProperty("data");
        var orderId = order.GetProperty("id").GetGuid();
        var implementationId = order.GetProperty("items")[0].GetProperty("id").GetGuid();
        var trainingId = order.GetProperty("items")[1].GetProperty("id").GetGuid();
        Assert.Equal(495m, order.GetProperty("total").GetDecimal());

        var partial = await acmeClient.PostAsync(
            $"/Sales/SalesOrders/CreateInvoice/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Partial",
                ["IssueDate"] = "2026-12-17",
                ["DueDate"] = "2026-12-31",
                ["Notes"] = "Milestone 1",
                ["Items[0].SalesOrderItemId"] = implementationId.ToString(),
                ["Items[0].Quantity"] = "1",
                ["Items[1].SalesOrderItemId"] = trainingId.ToString(),
                ["Items[1].Quantity"] = "1",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.OK, partial.StatusCode);
        using var partialJson = JsonDocument.Parse(await partial.Content.ReadAsStringAsync());
        Assert.True(partialJson.RootElement.GetProperty("success").GetBoolean());
        var firstInvoice = partialJson.RootElement.GetProperty("data");
        var firstInvoiceId = firstInvoice.GetProperty("id").GetGuid();
        Assert.Matches(new Regex(@"^INV-\d{4}-\d{4}$"), firstInvoice.GetProperty("invoiceNumber").GetString() ?? string.Empty);
        Assert.False(firstInvoice.GetProperty("isFullInvoice").GetBoolean());
        Assert.Equal("Partial invoice", firstInvoice.GetProperty("typeLabel").GetString());
        Assert.Equal(150m, firstInvoice.GetProperty("subtotal").GetDecimal());
        Assert.Equal(15m, firstInvoice.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(13.5m, firstInvoice.GetProperty("taxAmount").GetDecimal());
        Assert.Equal(148.5m, firstInvoice.GetProperty("total").GetDecimal());
        Assert.Equal(2, firstInvoice.GetProperty("items").GetArrayLength());

        using var afterPartial = JsonDocument.Parse(await acmeClient.GetStringAsync($"/Sales/SalesOrders/Get/{orderId}"));
        Assert.Equal("Partially invoiced", afterPartial.RootElement.GetProperty("statusLabel").GetString());
        Assert.Equal(148.5m, afterPartial.RootElement.GetProperty("invoicedTotal").GetDecimal());
        Assert.Equal(346.5m, afterPartial.RootElement.GetProperty("remainingAmount").GetDecimal());
        Assert.Equal(3m, afterPartial.RootElement.GetProperty("items")[0].GetProperty("remainingQuantity").GetDecimal());
        Assert.Equal(1, afterPartial.RootElement.GetProperty("invoices").GetArrayLength());

        var overInvoice = await acmeClient.PostAsync(
            $"/Sales/SalesOrders/CreateInvoice/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Partial",
                ["IssueDate"] = "2026-12-18",
                ["Items[0].SalesOrderItemId"] = implementationId.ToString(),
                ["Items[0].Quantity"] = "4",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, overInvoice.StatusCode);
        using var overJson = JsonDocument.Parse(await overInvoice.Content.ReadAsStringAsync());
        Assert.False(overJson.RootElement.GetProperty("success").GetBoolean());
        Assert.Contains("cannot exceed", overJson.RootElement.GetProperty("message").GetString());

        using var unchanged = JsonDocument.Parse(await acmeClient.GetStringAsync($"/Sales/SalesOrders/Get/{orderId}"));
        Assert.Equal(148.5m, unchanged.RootElement.GetProperty("invoicedTotal").GetDecimal());
        Assert.Equal(1, unchanged.RootElement.GetProperty("invoices").GetArrayLength());

        var full = await acmeClient.PostAsync(
            $"/Sales/SalesOrders/CreateInvoice/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Full",
                ["IssueDate"] = "2026-12-19",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, full.StatusCode);
        using var fullJson = JsonDocument.Parse(await full.Content.ReadAsStringAsync());
        var fullInvoice = fullJson.RootElement.GetProperty("data");
        var fullInvoiceId = fullInvoice.GetProperty("id").GetGuid();
        Assert.True(fullInvoice.GetProperty("isFullInvoice").GetBoolean());
        Assert.Equal("Full invoice", fullInvoice.GetProperty("typeLabel").GetString());
        Assert.Equal(350m, fullInvoice.GetProperty("subtotal").GetDecimal());
        Assert.Equal(35m, fullInvoice.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(31.5m, fullInvoice.GetProperty("taxAmount").GetDecimal());
        Assert.Equal(346.5m, fullInvoice.GetProperty("total").GetDecimal());

        using var closed = JsonDocument.Parse(await acmeClient.GetStringAsync($"/Sales/SalesOrders/Get/{orderId}"));
        Assert.Equal("Fully invoiced", closed.RootElement.GetProperty("statusLabel").GetString());
        Assert.Equal(495m, closed.RootElement.GetProperty("invoicedTotal").GetDecimal());
        Assert.Equal(0m, closed.RootElement.GetProperty("remainingAmount").GetDecimal());
        Assert.All(
            closed.RootElement.GetProperty("items").EnumerateArray(),
            item => Assert.Equal(0m, item.GetProperty("remainingQuantity").GetDecimal()));
        Assert.Equal(2, closed.RootElement.GetProperty("invoices").GetArrayLength());

        var fullAgain = await acmeClient.PostAsync(
            $"/Sales/SalesOrders/CreateInvoice/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Full",
                ["IssueDate"] = "2026-12-20",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, fullAgain.StatusCode);
        using var fullAgainJson = JsonDocument.Parse(await fullAgain.Content.ReadAsStringAsync());
        Assert.Contains("fully invoiced", fullAgainJson.RootElement.GetProperty("message").GetString());

        var blockedDelete = await acmeClient.PostAsync(
            $"/Sales/SalesOrders/Delete/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, blockedDelete.StatusCode);

        var blockedUpdate = await acmeClient.PostAsync(
            $"/Sales/SalesOrders/Update/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Title"] = "Should stay locked",
                ["CustomerName"] = "Invoice Buyer",
                ["IssueDate"] = "2026-12-17",
                ["Currency"] = "USD",
                ["DiscountAmount"] = "0",
                ["TaxPercent"] = "0",
                ["Items[0].Description"] = "Implementation",
                ["Items[0].Quantity"] = "1",
                ["Items[0].UnitPrice"] = "100",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, blockedUpdate.StatusCode);

        var invalidMode = await acmeClient.PostAsync(
            $"/Sales/SalesOrders/CreateInvoice/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Everything",
                ["IssueDate"] = "2026-12-20",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, invalidMode.StatusCode);

        var deleteFirst = await acmeClient.PostAsync(
            $"/Sales/SalesOrders/DeleteInvoice/{firstInvoiceId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, deleteFirst.StatusCode);
        using var afterFirstDelete = JsonDocument.Parse(await acmeClient.GetStringAsync($"/Sales/SalesOrders/Get/{orderId}"));
        Assert.Equal("Partially invoiced", afterFirstDelete.RootElement.GetProperty("statusLabel").GetString());
        Assert.Equal(346.5m, afterFirstDelete.RootElement.GetProperty("invoicedTotal").GetDecimal());
        Assert.Equal(148.5m, afterFirstDelete.RootElement.GetProperty("remainingAmount").GetDecimal());
        Assert.Equal(1, afterFirstDelete.RootElement.GetProperty("invoices").GetArrayLength());

        var deleteSecond = await acmeClient.PostAsync(
            $"/Sales/SalesOrders/DeleteInvoice/{fullInvoiceId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, deleteSecond.StatusCode);
        using var cleared = JsonDocument.Parse(await acmeClient.GetStringAsync($"/Sales/SalesOrders/Get/{orderId}"));
        Assert.Equal("Confirmed", cleared.RootElement.GetProperty("statusLabel").GetString());
        Assert.Equal(0m, cleared.RootElement.GetProperty("invoicedTotal").GetDecimal());
        Assert.Equal(495m, cleared.RootElement.GetProperty("remainingAmount").GetDecimal());
        Assert.Equal(0, cleared.RootElement.GetProperty("invoices").GetArrayLength());

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexLogin = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexLogin, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        var globexOrdersHtml = await globexClient.GetStringAsync("/Sales/SalesOrders");
        Assert.Contains("id=\"SalesOrdersPage\"", globexOrdersHtml);
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Sales/SalesOrders");

        var globexList = await globexClient.GetStringAsync("/Sales/SalesOrders/List");
        Assert.DoesNotContain("Integration invoice order", globexList);
        Assert.DoesNotContain("INV-", globexList);

        var crossTenantGet = await globexClient.GetAsync($"/Sales/SalesOrders/Get/{orderId}");
        Assert.Equal(HttpStatusCode.NotFound, crossTenantGet.StatusCode);
        var crossTenantInvoice = await globexClient.PostAsync(
            $"/Sales/SalesOrders/CreateInvoice/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Full",
                ["IssueDate"] = "2026-12-20",
                ["__RequestVerificationToken"] = globexToken
            }));
        Assert.Equal(HttpStatusCode.NotFound, crossTenantInvoice.StatusCode);

        using var quotationList = JsonDocument.Parse(await acmeClient.GetStringAsync("/Sales/Quotations/List"));
        var acmeQuotationId = quotationList.RootElement.EnumerateArray()
            .First(item => item.GetProperty("title").GetString() == "Implementation services quotation")
            .GetProperty("id")
            .GetGuid();
        var crossTenantCreate = await globexClient.PostAsync(
            "/Sales/SalesOrders/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["QuotationId"] = acmeQuotationId.ToString(),
                ["Title"] = "Cross tenant order",
                ["CustomerName"] = "Blocked",
                ["IssueDate"] = "2026-12-17",
                ["Currency"] = "USD",
                ["Items[0].Description"] = "Line",
                ["Items[0].Quantity"] = "1",
                ["Items[0].UnitPrice"] = "100",
                ["__RequestVerificationToken"] = globexToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, crossTenantCreate.StatusCode);

        using var readOnlyClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var readOnlyLogin = await GetAntiforgeryTokenAsync(readOnlyClient, "/Account/Login");
        await PostLoginAsync(readOnlyClient, readOnlyLogin, "user@acme.local", "User@12345", tenantSlug: "acme");

        var readOnlyPage = await readOnlyClient.GetAsync("/Sales/SalesOrders");
        Assert.Equal(HttpStatusCode.OK, readOnlyPage.StatusCode);
        var readOnlyHtml = await readOnlyPage.Content.ReadAsStringAsync();
        Assert.Contains("data-can-create=\"false\"", readOnlyHtml);
        Assert.Contains("SalesOrdersGrid", readOnlyHtml);

        var readOnlyToken = await GetAntiforgeryTokenAsync(readOnlyClient, "/Sales/SalesOrders");
        var readOnlyList = await readOnlyClient.GetStringAsync("/Sales/SalesOrders/List");
        Assert.Contains("Integration invoice order", readOnlyList);

        var readOnlyCreate = await readOnlyClient.PostAsync(
            "/Sales/SalesOrders/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Title"] = "Read-only attempt",
                ["CustomerName"] = "Blocked",
                ["IssueDate"] = "2026-12-17",
                ["Currency"] = "USD",
                ["Items[0].Description"] = "Line",
                ["Items[0].Quantity"] = "1",
                ["Items[0].UnitPrice"] = "100",
                ["__RequestVerificationToken"] = readOnlyToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, readOnlyCreate.StatusCode);
        Assert.Contains("AccessDenied", readOnlyCreate.Headers.Location?.OriginalString ?? string.Empty);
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
