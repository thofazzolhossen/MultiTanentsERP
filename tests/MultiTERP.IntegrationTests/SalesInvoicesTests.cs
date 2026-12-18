using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class SalesInvoicesTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public SalesInvoicesTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Sales_invoice_page_lists_bills_partial_and_full_and_reverses_invoices()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var pageResponse = await client.GetAsync("/Sales/SalesInvoices");
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("id=\"SalesInvoicesPage\"", pageHtml);
        Assert.Contains("SalesInvoicesGrid", pageHtml);
        Assert.Contains("SalesInvoices.js", pageHtml);
        Assert.Contains("siOrderSelect", pageHtml);
        Assert.Contains("data-can-create=\"true\"", pageHtml);
        Assert.Contains("data-can-send=\"true\"", pageHtml);
        Assert.Contains("data-can-delete=\"true\"", pageHtml);
        Assert.Contains("href=\"/Sales/SalesInvoices\"", pageHtml);
        Assert.Contains("Sales Invoice", pageHtml);
        Assert.Contains("data-list-url=\"/Sales/SalesInvoices/List\"", pageHtml);
        Assert.Contains("data-create-url=\"/Sales/SalesInvoices/Create/__id__\"", pageHtml);
        Assert.Contains("data-delete-url=\"/Sales/SalesInvoices/Delete/__id__\"", pageHtml);
        Assert.Contains("data-download-url=\"/Sales/SalesInvoices/DownloadPdf/__id__\"", pageHtml);
        Assert.Contains("data-send-url=\"/Sales/SalesInvoices/Send/__id__\"", pageHtml);
        Assert.Contains("siSendModal", pageHtml);
        Assert.Contains("data-eligible-orders-url=\"/Sales/SalesInvoices/EligibleOrders\"", pageHtml);
        Assert.Contains("data-get-url=\"/Sales/SalesInvoices/Get/__id__\"", pageHtml);
        Assert.Contains("data-get-order-url=\"/Sales/SalesInvoices/GetOrder/__id__\"", pageHtml);

        var token = await GetAntiforgeryTokenAsync(client, "/Sales/SalesInvoices");

        using var beforeSummary = JsonDocument.Parse(await client.GetStringAsync("/Sales/SalesInvoices/Summary"));
        var beforeCount = beforeSummary.RootElement.GetProperty("invoiceCount").GetInt32();
        var beforePartial = beforeSummary.RootElement.GetProperty("partialInvoiceCount").GetInt32();
        var beforeFull = beforeSummary.RootElement.GetProperty("fullInvoiceCount").GetInt32();
        var beforeTotal = beforeSummary.RootElement.GetProperty("totalInvoiced").GetDecimal();

        var createOrder = await client.PostAsync(
            "/Sales/SalesOrders/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Title"] = "Integration invoice page order",
                ["CustomerName"] = "Invoice Buyer",
                ["CompanyName"] = "Contoso",
                ["CustomerEmail"] = "buyer@contoso.example",
                ["CustomerPhone"] = "+1 555 0199",
                ["CustomerAddress"] = "100 Market Street",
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

        Assert.Equal(HttpStatusCode.OK, createOrder.StatusCode);
        using var orderJson = JsonDocument.Parse(await createOrder.Content.ReadAsStringAsync());
        var order = orderJson.RootElement.GetProperty("data");
        var orderId = order.GetProperty("id").GetGuid();
        var orderNumber = order.GetProperty("orderNumber").GetString() ?? string.Empty;
        var implementationId = order.GetProperty("items")[0].GetProperty("id").GetGuid();
        var trainingId = order.GetProperty("items")[1].GetProperty("id").GetGuid();
        Assert.Equal(495m, order.GetProperty("total").GetDecimal());

        using var eligibleJson = JsonDocument.Parse(
            await client.GetStringAsync("/Sales/SalesInvoices/EligibleOrders"));
        var eligibleOrder = eligibleJson.RootElement.EnumerateArray()
            .First(option => option.GetProperty("id").GetGuid() == orderId);
        Assert.Equal(orderNumber, eligibleOrder.GetProperty("orderNumber").GetString());
        Assert.Equal("Integration invoice page order", eligibleOrder.GetProperty("title").GetString());
        Assert.Equal("Invoice Buyer", eligibleOrder.GetProperty("customerName").GetString());
        Assert.Equal("Contoso", eligibleOrder.GetProperty("companyName").GetString());
        Assert.Equal("USD", eligibleOrder.GetProperty("currency").GetString());
        Assert.Equal(495m, eligibleOrder.GetProperty("total").GetDecimal());
        Assert.Equal(0m, eligibleOrder.GetProperty("invoicedTotal").GetDecimal());
        Assert.Equal(495m, eligibleOrder.GetProperty("remainingAmount").GetDecimal());
        Assert.Equal(2, eligibleOrder.GetProperty("remainingLineCount").GetInt32());
        Assert.Equal("Confirmed", eligibleOrder.GetProperty("statusLabel").GetString());

        var partialCreate = await client.PostAsync(
            $"/Sales/SalesInvoices/Create/{orderId}",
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

        Assert.Equal(HttpStatusCode.OK, partialCreate.StatusCode);
        using var partialJson = JsonDocument.Parse(await partialCreate.Content.ReadAsStringAsync());
        Assert.True(partialJson.RootElement.GetProperty("success").GetBoolean());
        var partial = partialJson.RootElement.GetProperty("data");
        var partialId = partial.GetProperty("id").GetGuid();
        var partialNumber = partial.GetProperty("invoiceNumber").GetString() ?? string.Empty;
        Assert.Matches(new Regex(@"^INV-\d{4}-\d{4}$"), partialNumber);
        Assert.Equal("Partial invoice", partial.GetProperty("typeLabel").GetString());
        Assert.False(partial.GetProperty("isFullInvoice").GetBoolean());
        Assert.Equal(150m, partial.GetProperty("subtotal").GetDecimal());
        Assert.Equal(15m, partial.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(13.5m, partial.GetProperty("taxAmount").GetDecimal());
        Assert.Equal(148.5m, partial.GetProperty("total").GetDecimal());
        Assert.Equal("Integration invoice page order", partial.GetProperty("salesOrderTitle").GetString());
        Assert.Equal("Invoice Buyer", partial.GetProperty("customerName").GetString());
        Assert.Equal("buyer@contoso.example", partial.GetProperty("customerEmail").GetString());
        Assert.Equal("+1 555 0199", partial.GetProperty("customerPhone").GetString());
        Assert.Equal(346.5m, partial.GetProperty("dueAmount").GetDecimal());
        var partialDueServices = partial.GetProperty("dueServices");
        Assert.Equal(2, partialDueServices.GetArrayLength());
        Assert.Equal("Implementation", partialDueServices[0].GetProperty("description").GetString());
        Assert.Equal(3m, partialDueServices[0].GetProperty("remainingQuantity").GetDecimal());
        Assert.Equal(300m, partialDueServices[0].GetProperty("amount").GetDecimal());
        Assert.Equal("Training", partialDueServices[1].GetProperty("description").GetString());
        Assert.Equal(1m, partialDueServices[1].GetProperty("remainingQuantity").GetDecimal());
        Assert.Equal(50m, partialDueServices[1].GetProperty("amount").GetDecimal());

        var invoiceList = await client.GetStringAsync("/Sales/SalesInvoices/List");
        Assert.Contains(partialNumber, invoiceList);
        Assert.Contains(orderNumber, invoiceList);
        Assert.Contains("Integration invoice page order", invoiceList);
        Assert.Contains("Invoice Buyer", invoiceList);
        Assert.Contains("Partial invoice", invoiceList);

        using var loadedPartial = JsonDocument.Parse(
            await client.GetStringAsync($"/Sales/SalesInvoices/Get/{partialId}"));
        Assert.Equal(partialNumber, loadedPartial.RootElement.GetProperty("invoiceNumber").GetString());
        Assert.Equal(orderId, loadedPartial.RootElement.GetProperty("salesOrderId").GetGuid());
        Assert.Equal("Integration invoice page order", loadedPartial.RootElement.GetProperty("salesOrderTitle").GetString());
        Assert.Equal("Contoso", loadedPartial.RootElement.GetProperty("companyName").GetString());
        Assert.Equal("100 Market Street", loadedPartial.RootElement.GetProperty("customerAddress").GetString());
        Assert.Equal("Milestone 1", loadedPartial.RootElement.GetProperty("notes").GetString());
        Assert.Equal("2026-12-31", loadedPartial.RootElement.GetProperty("dueDate").GetString()![..10]);
        Assert.Equal("+1 555 0199", loadedPartial.RootElement.GetProperty("customerPhone").GetString());
        Assert.Equal(346.5m, loadedPartial.RootElement.GetProperty("dueAmount").GetDecimal());
        Assert.Equal(2, loadedPartial.RootElement.GetProperty("dueServices").GetArrayLength());
        Assert.Equal(2, loadedPartial.RootElement.GetProperty("items").GetArrayLength());

        var download = await client.GetAsync($"/Sales/SalesInvoices/DownloadPdf/{partialId}");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("application/pdf", download.Content.Headers.ContentType?.MediaType);
        Assert.Contains(
            partialNumber,
            download.Content.Headers.ContentDisposition?.FileName ?? string.Empty);
        var pdf = await download.Content.ReadAsByteArrayAsync();
        Assert.True(pdf.Length > 1000);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));

        var sendEmail = await client.PostAsync(
            $"/Sales/SalesInvoices/Send/{partialId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Channel"] = "Email",
                ["Recipient"] = "buyer@contoso.example",
                ["Message"] = "Please pay the attached invoice.",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, sendEmail.StatusCode);

        using var emailJson = JsonDocument.Parse(await sendEmail.Content.ReadAsStringAsync());
        Assert.True(emailJson.RootElement.GetProperty("success").GetBoolean());
        Assert.True(emailJson.RootElement.GetProperty("delivered").GetBoolean());
        Assert.Equal("Email", emailJson.RootElement.GetProperty("data").GetProperty("channelLabel").GetString());

        var sendWhatsApp = await client.PostAsync(
            $"/Sales/SalesInvoices/Send/{partialId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Channel"] = "WhatsApp",
                ["Recipient"] = "+1 555 0199",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, sendWhatsApp.StatusCode);

        using var whatsappJson = JsonDocument.Parse(await sendWhatsApp.Content.ReadAsStringAsync());
        Assert.True(whatsappJson.RootElement.GetProperty("success").GetBoolean());
        Assert.True(whatsappJson.RootElement.GetProperty("manualAction").GetBoolean());
        Assert.StartsWith(
            "https://wa.me/15550199?text=",
            whatsappJson.RootElement.GetProperty("data").GetProperty("shareUrl").GetString());

        var invalidRecipient = await client.PostAsync(
            $"/Sales/SalesInvoices/Send/{partialId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Channel"] = "Email",
                ["Recipient"] = "not-an-email",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, invalidRecipient.StatusCode);

        using var partialSummary = JsonDocument.Parse(await client.GetStringAsync("/Sales/SalesInvoices/Summary"));
        Assert.Equal(beforeCount + 1, partialSummary.RootElement.GetProperty("invoiceCount").GetInt32());
        Assert.Equal(beforePartial + 1, partialSummary.RootElement.GetProperty("partialInvoiceCount").GetInt32());
        Assert.Equal(beforeFull, partialSummary.RootElement.GetProperty("fullInvoiceCount").GetInt32());
        Assert.Equal(beforeTotal + 148.5m, partialSummary.RootElement.GetProperty("totalInvoiced").GetDecimal());
        Assert.Equal(13.5m, partialSummary.RootElement.GetProperty("totalTax").GetDecimal());
        Assert.Equal(15m, partialSummary.RootElement.GetProperty("totalDiscount").GetDecimal());

        using var partialOrder = JsonDocument.Parse(
            await client.GetStringAsync($"/Sales/SalesInvoices/GetOrder/{orderId}"));
        Assert.Equal("Partially invoiced", partialOrder.RootElement.GetProperty("statusLabel").GetString());
        Assert.Equal(148.5m, partialOrder.RootElement.GetProperty("invoicedTotal").GetDecimal());
        Assert.Equal(346.5m, partialOrder.RootElement.GetProperty("remainingAmount").GetDecimal());
        Assert.Equal(3m, partialOrder.RootElement.GetProperty("items")[0].GetProperty("remainingQuantity").GetDecimal());
        Assert.Equal(1m, partialOrder.RootElement.GetProperty("items")[1].GetProperty("remainingQuantity").GetDecimal());

        var overInvoice = await client.PostAsync(
            $"/Sales/SalesInvoices/Create/{orderId}",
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
        Assert.Contains("cannot exceed", overJson.RootElement.GetProperty("message").GetString());

        var invalidMode = await client.PostAsync(
            $"/Sales/SalesInvoices/Create/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Everything",
                ["IssueDate"] = "2026-12-18",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, invalidMode.StatusCode);
        using var invalidModeJson = JsonDocument.Parse(await invalidMode.Content.ReadAsStringAsync());
        Assert.False(invalidModeJson.RootElement.GetProperty("success").GetBoolean());
        Assert.True(invalidModeJson.RootElement.GetProperty("errors").TryGetProperty("Mode", out _));

        var fullCreate = await client.PostAsync(
            $"/Sales/SalesInvoices/Create/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Full",
                ["IssueDate"] = "2026-12-19",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, fullCreate.StatusCode);
        using var fullJson = JsonDocument.Parse(await fullCreate.Content.ReadAsStringAsync());
        var full = fullJson.RootElement.GetProperty("data");
        var fullId = full.GetProperty("id").GetGuid();
        var fullNumber = full.GetProperty("invoiceNumber").GetString() ?? string.Empty;
        Assert.NotEqual(partialNumber, fullNumber);
        Assert.True(full.GetProperty("isFullInvoice").GetBoolean());
        Assert.Equal("Full invoice", full.GetProperty("typeLabel").GetString());
        Assert.Equal(0m, full.GetProperty("dueAmount").GetDecimal());
        Assert.Equal(0, full.GetProperty("dueServices").GetArrayLength());
        Assert.Equal(350m, full.GetProperty("subtotal").GetDecimal());
        Assert.Equal(35m, full.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(31.5m, full.GetProperty("taxAmount").GetDecimal());
        Assert.Equal(346.5m, full.GetProperty("total").GetDecimal());

        using var closedOrder = JsonDocument.Parse(
            await client.GetStringAsync($"/Sales/SalesInvoices/GetOrder/{orderId}"));
        Assert.Equal("Fully invoiced", closedOrder.RootElement.GetProperty("statusLabel").GetString());
        Assert.Equal(495m, closedOrder.RootElement.GetProperty("invoicedTotal").GetDecimal());
        Assert.Equal(0m, closedOrder.RootElement.GetProperty("remainingAmount").GetDecimal());

        using var closedEligible = JsonDocument.Parse(
            await client.GetStringAsync("/Sales/SalesInvoices/EligibleOrders"));
        Assert.DoesNotContain(
            closedEligible.RootElement.EnumerateArray(),
            option => option.GetProperty("id").GetGuid() == orderId);

        using var closedSummary = JsonDocument.Parse(await client.GetStringAsync("/Sales/SalesInvoices/Summary"));
        Assert.Equal(beforeCount + 2, closedSummary.RootElement.GetProperty("invoiceCount").GetInt32());
        Assert.Equal(beforeFull + 1, closedSummary.RootElement.GetProperty("fullInvoiceCount").GetInt32());
        Assert.Equal(beforeTotal + 495m, closedSummary.RootElement.GetProperty("totalInvoiced").GetDecimal());

        var fullAgain = await client.PostAsync(
            $"/Sales/SalesInvoices/Create/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Full",
                ["IssueDate"] = "2026-12-20",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, fullAgain.StatusCode);
        using var fullAgainJson = JsonDocument.Parse(await fullAgain.Content.ReadAsStringAsync());
        Assert.Contains("fully invoiced", fullAgainJson.RootElement.GetProperty("message").GetString());

        var deleteFull = await client.PostAsync(
            $"/Sales/SalesInvoices/Delete/{fullId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, deleteFull.StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/Sales/SalesInvoices/Get/{fullId}")).StatusCode);

        using var reopenedOrder = JsonDocument.Parse(
            await client.GetStringAsync($"/Sales/SalesInvoices/GetOrder/{orderId}"));
        Assert.Equal("Partially invoiced", reopenedOrder.RootElement.GetProperty("statusLabel").GetString());
        Assert.Equal(148.5m, reopenedOrder.RootElement.GetProperty("invoicedTotal").GetDecimal());
        Assert.Equal(346.5m, reopenedOrder.RootElement.GetProperty("remainingAmount").GetDecimal());

        using var reopenedEligible = JsonDocument.Parse(
            await client.GetStringAsync("/Sales/SalesInvoices/EligibleOrders"));
        Assert.Contains(
            reopenedEligible.RootElement.EnumerateArray(),
            option => option.GetProperty("id").GetGuid() == orderId);

        var deletePartial = await client.PostAsync(
            $"/Sales/SalesInvoices/Delete/{partialId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, deletePartial.StatusCode);

        using var clearedOrder = JsonDocument.Parse(
            await client.GetStringAsync($"/Sales/SalesInvoices/GetOrder/{orderId}"));
        Assert.Equal("Confirmed", clearedOrder.RootElement.GetProperty("statusLabel").GetString());
        Assert.Equal(0m, clearedOrder.RootElement.GetProperty("invoicedTotal").GetDecimal());
        Assert.Equal(495m, clearedOrder.RootElement.GetProperty("remainingAmount").GetDecimal());
        Assert.All(
            clearedOrder.RootElement.GetProperty("items").EnumerateArray(),
            item => Assert.Equal(0m, item.GetProperty("invoicedQuantity").GetDecimal()));

        var finalList = await client.GetStringAsync("/Sales/SalesInvoices/List");
        Assert.DoesNotContain(partialNumber, finalList);
        Assert.DoesNotContain(fullNumber, finalList);

        using var clearedSummary = JsonDocument.Parse(await client.GetStringAsync("/Sales/SalesInvoices/Summary"));
        Assert.Equal(beforeCount, clearedSummary.RootElement.GetProperty("invoiceCount").GetInt32());
        Assert.Equal(beforeTotal, clearedSummary.RootElement.GetProperty("totalInvoiced").GetDecimal());

        var missing = await client.GetAsync($"/Sales/SalesInvoices/Get/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Sales_invoice_page_is_tenant_scoped_and_respects_read_only_permissions()
    {
        using var acmeClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var acmeLogin = await GetAntiforgeryTokenAsync(acmeClient, "/Account/Login");
        await PostLoginAsync(acmeClient, acmeLogin, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var acmeToken = await GetAntiforgeryTokenAsync(acmeClient, "/Sales/SalesInvoices");
        var createOrder = await acmeClient.PostAsync(
            "/Sales/SalesOrders/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Title"] = "Cross-tenant invoice order",
                ["CustomerName"] = "Scoped Buyer",
                ["CompanyName"] = "Contoso",
                ["CustomerEmail"] = "scoped@contoso.example",
                ["CustomerAddress"] = "200 Market Street",
                ["IssueDate"] = "2026-12-17",
                ["Currency"] = "USD",
                ["DiscountAmount"] = "0",
                ["TaxPercent"] = "0",
                ["Status"] = "1",
                ["Items[0].Description"] = "Consulting",
                ["Items[0].Quantity"] = "2",
                ["Items[0].UnitPrice"] = "50",
                ["__RequestVerificationToken"] = acmeToken
            }));

        Assert.Equal(HttpStatusCode.OK, createOrder.StatusCode);
        using var orderJson = JsonDocument.Parse(await createOrder.Content.ReadAsStringAsync());
        var orderId = orderJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        var itemId = orderJson.RootElement.GetProperty("data").GetProperty("items")[0].GetProperty("id").GetGuid();

        var createInvoice = await acmeClient.PostAsync(
            $"/Sales/SalesInvoices/Create/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Partial",
                ["IssueDate"] = "2026-12-17",
                ["DueDate"] = "2026-12-31",
                ["Notes"] = "Scoped invoice",
                ["Items[0].SalesOrderItemId"] = itemId.ToString(),
                ["Items[0].Quantity"] = "1",
                ["__RequestVerificationToken"] = acmeToken
            }));

        Assert.Equal(HttpStatusCode.OK, createInvoice.StatusCode);
        using var invoiceJson = JsonDocument.Parse(await createInvoice.Content.ReadAsStringAsync());
        var invoiceId = invoiceJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        var invoiceNumber = invoiceJson.RootElement.GetProperty("data").GetProperty("invoiceNumber").GetString() ?? string.Empty;
        Assert.Equal(50m, invoiceJson.RootElement.GetProperty("data").GetProperty("total").GetDecimal());

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexLogin = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexLogin, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        var globexPage = await globexClient.GetAsync("/Sales/SalesInvoices");
        var globexHtml = await globexPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, globexPage.StatusCode);
        Assert.Contains("id=\"SalesInvoicesPage\"", globexHtml);
        Assert.Contains("href=\"/Sales/SalesInvoices\"", globexHtml);
        Assert.Contains("data-can-create=\"true\"", globexHtml);
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Sales/SalesInvoices");

        var globexList = await globexClient.GetStringAsync("/Sales/SalesInvoices/List");
        Assert.DoesNotContain(invoiceNumber, globexList);
        Assert.DoesNotContain("Cross-tenant invoice order", globexList);
        Assert.DoesNotContain("Scoped Buyer", globexList);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await globexClient.GetAsync($"/Sales/SalesInvoices/Get/{invoiceId}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await globexClient.GetAsync($"/Sales/SalesInvoices/GetOrder/{orderId}")).StatusCode);

        using var globexEligible = JsonDocument.Parse(
            await globexClient.GetStringAsync("/Sales/SalesInvoices/EligibleOrders"));
        Assert.DoesNotContain(
            globexEligible.RootElement.EnumerateArray(),
            option => option.GetProperty("id").GetGuid() == orderId);

        var globexCreate = await globexClient.PostAsync(
            $"/Sales/SalesInvoices/Create/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Full",
                ["IssueDate"] = "2026-12-18",
                ["__RequestVerificationToken"] = globexToken
            }));
        Assert.Equal(HttpStatusCode.NotFound, globexCreate.StatusCode);

        var globexDelete = await globexClient.PostAsync(
            $"/Sales/SalesInvoices/Delete/{invoiceId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = globexToken
            }));
        Assert.Equal(HttpStatusCode.NotFound, globexDelete.StatusCode);

        using var globexSummary = JsonDocument.Parse(
            await globexClient.GetStringAsync("/Sales/SalesInvoices/Summary"));
        Assert.Equal(0, globexSummary.RootElement.GetProperty("invoiceCount").GetInt32());
        Assert.Equal(0m, globexSummary.RootElement.GetProperty("totalInvoiced").GetDecimal());

        using var readOnlyClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var readOnlyLogin = await GetAntiforgeryTokenAsync(readOnlyClient, "/Account/Login");
        await PostLoginAsync(readOnlyClient, readOnlyLogin, "user@acme.local", "User@12345", tenantSlug: "acme");

        var readOnlyPage = await readOnlyClient.GetAsync("/Sales/SalesInvoices");
        var readOnlyHtml = await readOnlyPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, readOnlyPage.StatusCode);
        Assert.Contains("id=\"SalesInvoicesPage\"", readOnlyHtml);
        Assert.Contains("href=\"/Sales/SalesInvoices\"", readOnlyHtml);
        Assert.Contains("data-can-create=\"false\"", readOnlyHtml);
        Assert.Contains("data-can-delete=\"false\"", readOnlyHtml);
        Assert.DoesNotContain("id=\"siAddInvoice\"", readOnlyHtml);
        var readOnlyToken = await GetAntiforgeryTokenAsync(readOnlyClient, "/Sales/SalesInvoices");

        var readOnlyList = await readOnlyClient.GetStringAsync("/Sales/SalesInvoices/List");
        Assert.Contains(invoiceNumber, readOnlyList);
        Assert.Contains("Cross-tenant invoice order", readOnlyList);
        Assert.Contains("Scoped Buyer", readOnlyList);

        using var readOnlyInvoice = JsonDocument.Parse(
            await readOnlyClient.GetStringAsync($"/Sales/SalesInvoices/Get/{invoiceId}"));
        Assert.Equal(invoiceNumber, readOnlyInvoice.RootElement.GetProperty("invoiceNumber").GetString());
        Assert.Equal("Scoped Buyer", readOnlyInvoice.RootElement.GetProperty("customerName").GetString());

        using var readOnlyOrder = JsonDocument.Parse(
            await readOnlyClient.GetStringAsync($"/Sales/SalesInvoices/GetOrder/{orderId}"));
        Assert.Equal("Partially invoiced", readOnlyOrder.RootElement.GetProperty("statusLabel").GetString());
        Assert.Equal(50m, readOnlyOrder.RootElement.GetProperty("invoicedTotal").GetDecimal());
        Assert.Equal(50m, readOnlyOrder.RootElement.GetProperty("remainingAmount").GetDecimal());

        using var readOnlyEligible = JsonDocument.Parse(
            await readOnlyClient.GetStringAsync("/Sales/SalesInvoices/EligibleOrders"));
        Assert.Contains(
            readOnlyEligible.RootElement.EnumerateArray(),
            option => option.GetProperty("id").GetGuid() == orderId);

        using var readOnlySummary = JsonDocument.Parse(
            await readOnlyClient.GetStringAsync("/Sales/SalesInvoices/Summary"));
        Assert.True(readOnlySummary.RootElement.GetProperty("invoiceCount").GetInt32() >= 1);
        Assert.True(readOnlySummary.RootElement.GetProperty("partialInvoiceCount").GetInt32() >= 1);
        Assert.True(readOnlySummary.RootElement.GetProperty("totalInvoiced").GetDecimal() >= 50m);

        var readOnlyCreate = await readOnlyClient.PostAsync(
            $"/Sales/SalesInvoices/Create/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Full",
                ["IssueDate"] = "2026-12-18",
                ["__RequestVerificationToken"] = readOnlyToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, readOnlyCreate.StatusCode);
        Assert.Contains("AccessDenied", readOnlyCreate.Headers.Location?.OriginalString ?? string.Empty);

        var readOnlyDelete = await readOnlyClient.PostAsync(
            $"/Sales/SalesInvoices/Delete/{invoiceId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = readOnlyToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, readOnlyDelete.StatusCode);
        Assert.Contains("AccessDenied", readOnlyDelete.Headers.Location?.OriginalString ?? string.Empty);

        using var invoiceStillThere = JsonDocument.Parse(
            await acmeClient.GetStringAsync($"/Sales/SalesInvoices/Get/{invoiceId}"));
        Assert.Equal(invoiceNumber, invoiceStillThere.RootElement.GetProperty("invoiceNumber").GetString());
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
