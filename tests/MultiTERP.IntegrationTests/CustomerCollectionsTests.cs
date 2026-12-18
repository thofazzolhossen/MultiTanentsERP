using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class CustomerCollectionsTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public CustomerCollectionsTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Customer_collection_allocates_one_payment_across_multiple_invoices()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var pageResponse = await client.GetAsync("/Sales/CustomerCollections");
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("id=\"CustomerCollectionsPage\"", pageHtml);
        Assert.Contains("CustomerCollectionsGrid", pageHtml);
        Assert.Contains("CustomerCollections.js", pageHtml);
        Assert.Contains("ccCollectionModal", pageHtml);
        Assert.Contains("data-can-create=\"true\"", pageHtml);
        Assert.Contains("data-can-delete=\"true\"", pageHtml);
        Assert.Contains("href=\"/Sales/CustomerCollections\"", pageHtml);
        Assert.Contains("Customer Collection", pageHtml);
        Assert.Contains("data-list-url=\"/Sales/CustomerCollections/List\"", pageHtml);
        Assert.Contains("data-create-url=\"/Sales/CustomerCollections/Create\"", pageHtml);
        Assert.Contains("data-delete-url=\"/Sales/CustomerCollections/Delete/__id__\"", pageHtml);
        Assert.Contains("data-eligible-invoices-url=\"/Sales/CustomerCollections/EligibleInvoices\"", pageHtml);

        var token = await GetAntiforgeryTokenAsync(client, "/Sales/CustomerCollections");

        var createOrder = await client.PostAsync(
            "/Sales/SalesOrders/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Title"] = "Collection allocation order",
                ["CustomerName"] = "Collection Buyer",
                ["CompanyName"] = "CollectCo",
                ["CustomerEmail"] = "collections@collectco.example",
                ["CustomerPhone"] = "+1 555 0177",
                ["CustomerAddress"] = "18 Ledger Lane",
                ["IssueDate"] = "2026-12-18",
                ["Currency"] = "USD",
                ["DiscountAmount"] = "0",
                ["TaxPercent"] = "0",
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
        var implementationId = order.GetProperty("items")[0].GetProperty("id").GetGuid();
        var trainingId = order.GetProperty("items")[1].GetProperty("id").GetGuid();
        Assert.Equal(500m, order.GetProperty("total").GetDecimal());

        var firstCreate = await client.PostAsync(
            $"/Sales/SalesInvoices/Create/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Partial",
                ["IssueDate"] = "2026-12-18",
                ["Items[0].SalesOrderItemId"] = implementationId.ToString(),
                ["Items[0].Quantity"] = "1",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, firstCreate.StatusCode);
        using var firstJson = JsonDocument.Parse(await firstCreate.Content.ReadAsStringAsync());
        var firstInvoice = firstJson.RootElement.GetProperty("data");
        var firstInvoiceId = firstInvoice.GetProperty("id").GetGuid();
        var firstInvoiceNumber = firstInvoice.GetProperty("invoiceNumber").GetString() ?? string.Empty;
        Assert.Equal(100m, firstInvoice.GetProperty("total").GetDecimal());

        var secondCreate = await client.PostAsync(
            $"/Sales/SalesInvoices/Create/{orderId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Mode"] = "Partial",
                ["IssueDate"] = "2026-12-18",
                ["Items[0].SalesOrderItemId"] = trainingId.ToString(),
                ["Items[0].Quantity"] = "1",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, secondCreate.StatusCode);
        using var secondJson = JsonDocument.Parse(await secondCreate.Content.ReadAsStringAsync());
        var secondInvoice = secondJson.RootElement.GetProperty("data");
        var secondInvoiceId = secondInvoice.GetProperty("id").GetGuid();
        var secondInvoiceNumber = secondInvoice.GetProperty("invoiceNumber").GetString() ?? string.Empty;
        Assert.Equal(50m, secondInvoice.GetProperty("total").GetDecimal());

        using var beforeSummary = JsonDocument.Parse(
            await client.GetStringAsync("/Sales/CustomerCollections/Summary"));
        var beforeBalance = beforeSummary.RootElement.GetProperty("outstandingInvoiceBalance").GetDecimal();
        Assert.Equal(0, beforeSummary.RootElement.GetProperty("collectionCount").GetInt32());
        Assert.True(beforeBalance >= 150m);

        using var eligibleJson = JsonDocument.Parse(
            await client.GetStringAsync("/Sales/CustomerCollections/EligibleInvoices"));
        var eligible = eligibleJson.RootElement.EnumerateArray().ToList();
        var firstOption = eligible.First(option => option.GetProperty("invoiceId").GetGuid() == firstInvoiceId);
        var secondOption = eligible.First(option => option.GetProperty("invoiceId").GetGuid() == secondInvoiceId);
        Assert.Equal(firstInvoiceNumber, firstOption.GetProperty("invoiceNumber").GetString());
        Assert.Equal("Collection Buyer", firstOption.GetProperty("customerName").GetString());
        Assert.Equal("CollectCo", firstOption.GetProperty("companyName").GetString());
        Assert.Equal("collections@collectco.example", firstOption.GetProperty("customerEmail").GetString());
        Assert.Equal(100m, firstOption.GetProperty("outstandingAmount").GetDecimal());
        Assert.Equal(50m, secondOption.GetProperty("outstandingAmount").GetDecimal());

        var createCollection = await client.PostAsync(
            "/Sales/CustomerCollections/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["CollectionDate"] = "2026-12-18",
                ["PaymentMethod"] = "Bank Transfer",
                ["Reference"] = "BANK-7788",
                ["Notes"] = "Part payment across two invoices",
                ["Amount"] = "120.00",
                ["Allocations[0].SalesInvoiceId"] = firstInvoiceId.ToString(),
                ["Allocations[0].Amount"] = "80.00",
                ["Allocations[1].SalesInvoiceId"] = secondInvoiceId.ToString(),
                ["Allocations[1].Amount"] = "40.00",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.OK, createCollection.StatusCode);
        using var collectionJson = JsonDocument.Parse(await createCollection.Content.ReadAsStringAsync());
        Assert.True(collectionJson.RootElement.GetProperty("success").GetBoolean());
        var collection = collectionJson.RootElement.GetProperty("data");
        var collectionId = collection.GetProperty("id").GetGuid();
        var collectionNumber = collection.GetProperty("collectionNumber").GetString() ?? string.Empty;
        Assert.Matches(new Regex(@"^COL-\d{4}-\d{4}$"), collectionNumber);
        Assert.Equal("Collection Buyer", collection.GetProperty("customerName").GetString());
        Assert.Equal("CollectCo", collection.GetProperty("companyName").GetString());
        Assert.Equal("USD", collection.GetProperty("currency").GetString());
        Assert.Equal(120m, collection.GetProperty("amount").GetDecimal());
        Assert.Equal("Bank Transfer", collection.GetProperty("paymentMethod").GetString());
        var allocations = collection.GetProperty("allocations").EnumerateArray().ToList();
        Assert.Equal(2, allocations.Count);
        var firstAllocation = allocations.First(allocation =>
            allocation.GetProperty("salesInvoiceId").GetGuid() == firstInvoiceId);
        Assert.Equal(80m, firstAllocation.GetProperty("allocatedAmount").GetDecimal());
        Assert.Equal(20m, firstAllocation.GetProperty("invoiceDueAmount").GetDecimal());
        var secondAllocation = allocations.First(allocation =>
            allocation.GetProperty("salesInvoiceId").GetGuid() == secondInvoiceId);
        Assert.Equal(40m, secondAllocation.GetProperty("allocatedAmount").GetDecimal());
        Assert.Equal(10m, secondAllocation.GetProperty("invoiceDueAmount").GetDecimal());

        var collectionList = await client.GetStringAsync("/Sales/CustomerCollections/List");
        Assert.Contains(collectionNumber, collectionList);
        Assert.Contains("Collection Buyer", collectionList);
        Assert.Contains("Bank Transfer", collectionList);

        using var loadedCollection = JsonDocument.Parse(
            await client.GetStringAsync($"/Sales/CustomerCollections/Get/{collectionId}"));
        Assert.Equal(collectionNumber, loadedCollection.RootElement.GetProperty("collectionNumber").GetString());
        Assert.Equal(2, loadedCollection.RootElement.GetProperty("allocations").GetArrayLength());

        using var afterFirstSummary = JsonDocument.Parse(
            await client.GetStringAsync("/Sales/CustomerCollections/Summary"));
        Assert.Equal(1, afterFirstSummary.RootElement.GetProperty("collectionCount").GetInt32());
        Assert.Equal(120m, afterFirstSummary.RootElement.GetProperty("totalCollected").GetDecimal());
        Assert.Equal(120m, afterFirstSummary.RootElement.GetProperty("totalAllocated").GetDecimal());
        Assert.Equal(0m, afterFirstSummary.RootElement.GetProperty("unallocatedAmount").GetDecimal());
        Assert.Equal(
            beforeBalance - 120m,
            afterFirstSummary.RootElement.GetProperty("outstandingInvoiceBalance").GetDecimal());

        using var ordersAfterFirst = JsonDocument.Parse(await client.GetStringAsync("/Sales/SalesOrders/List"));
        var orderRow = ordersAfterFirst.RootElement.EnumerateArray()
            .First(row => row.GetProperty("id").GetGuid() == orderId);
        Assert.Equal(2, orderRow.GetProperty("invoiceCount").GetInt32());
        Assert.Equal(2, orderRow.GetProperty("dueInvoiceCount").GetInt32());

        var settleCollection = await client.PostAsync(
            "/Sales/CustomerCollections/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["CollectionDate"] = "2026-12-19",
                ["PaymentMethod"] = "Cash",
                ["Amount"] = "30.00",
                ["Allocations[0].SalesInvoiceId"] = firstInvoiceId.ToString(),
                ["Allocations[0].Amount"] = "20.00",
                ["Allocations[1].SalesInvoiceId"] = secondInvoiceId.ToString(),
                ["Allocations[1].Amount"] = "10.00",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, settleCollection.StatusCode);
        using var settleJson = JsonDocument.Parse(await settleCollection.Content.ReadAsStringAsync());
        var settleId = settleJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        using var ordersSettled = JsonDocument.Parse(await client.GetStringAsync("/Sales/SalesOrders/List"));
        var settledRow = ordersSettled.RootElement.EnumerateArray()
            .First(row => row.GetProperty("id").GetGuid() == orderId);
        Assert.Equal(0, settledRow.GetProperty("dueInvoiceCount").GetInt32());

        using var eligibleAfterSettle = JsonDocument.Parse(
            await client.GetStringAsync("/Sales/CustomerCollections/EligibleInvoices"));
        Assert.DoesNotContain(
            eligibleAfterSettle.RootElement.EnumerateArray(),
            option => option.GetProperty("invoiceId").GetGuid() == firstInvoiceId);

        using var firstInvoiceAfter = JsonDocument.Parse(
            await client.GetStringAsync($"/Sales/SalesInvoices/Get/{firstInvoiceId}"));
        Assert.Equal(100m, firstInvoiceAfter.RootElement.GetProperty("allocatedAmount").GetDecimal());
        Assert.Equal(250m, firstInvoiceAfter.RootElement.GetProperty("dueAmount").GetDecimal());

        var deleteSettle = await client.PostAsync(
            $"/Sales/CustomerCollections/Delete/{settleId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, deleteSettle.StatusCode);

        using var ordersAfterDelete = JsonDocument.Parse(await client.GetStringAsync("/Sales/SalesOrders/List"));
        var restoredRow = ordersAfterDelete.RootElement.EnumerateArray()
            .First(row => row.GetProperty("id").GetGuid() == orderId);
        Assert.Equal(2, restoredRow.GetProperty("dueInvoiceCount").GetInt32());

        var deleteFirst = await client.PostAsync(
            $"/Sales/CustomerCollections/Delete/{collectionId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, deleteFirst.StatusCode);

        using var afterDeleteSummary = JsonDocument.Parse(
            await client.GetStringAsync("/Sales/CustomerCollections/Summary"));
        Assert.Equal(0, afterDeleteSummary.RootElement.GetProperty("collectionCount").GetInt32());
        Assert.Equal(0m, afterDeleteSummary.RootElement.GetProperty("totalCollected").GetDecimal());
        Assert.Equal(beforeBalance, afterDeleteSummary.RootElement.GetProperty("outstandingInvoiceBalance").GetDecimal());

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/Sales/CustomerCollections/Get/{collectionId}")).StatusCode);

        using var readOnlyClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var readOnlyLogin = await GetAntiforgeryTokenAsync(readOnlyClient, "/Account/Login");
        await PostLoginAsync(readOnlyClient, readOnlyLogin, "user@acme.local", "User@12345", tenantSlug: "acme");

        var readOnlyPage = await readOnlyClient.GetAsync("/Sales/CustomerCollections");
        var readOnlyHtml = await readOnlyPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, readOnlyPage.StatusCode);
        Assert.Contains("id=\"CustomerCollectionsPage\"", readOnlyHtml);
        Assert.Contains("data-can-create=\"false\"", readOnlyHtml);
        Assert.Contains("data-can-delete=\"false\"", readOnlyHtml);
        Assert.DoesNotContain("id=\"ccAddCollection\"", readOnlyHtml);

        var readOnlyToken = await GetAntiforgeryTokenAsync(readOnlyClient, "/Sales/CustomerCollections");
        var readOnlyCreate = await readOnlyClient.PostAsync(
            "/Sales/CustomerCollections/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["CollectionDate"] = "2026-12-18",
                ["Amount"] = "10.00",
                ["Allocations[0].SalesInvoiceId"] = firstInvoiceId.ToString(),
                ["Allocations[0].Amount"] = "10.00",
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
