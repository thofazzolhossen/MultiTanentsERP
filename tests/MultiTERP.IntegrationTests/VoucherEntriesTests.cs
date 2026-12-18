using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class VoucherEntriesTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public VoucherEntriesTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Tenant_admin_can_manage_balanced_vouchers_and_posted_vouchers_lock()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var pageResponse = await client.GetAsync("/Accounts/VoucherEntries");
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("id=\"VoucherEntriesPage\"", pageHtml);
        Assert.Contains("id=\"VoucherEntriesGrid\"", pageHtml);
        Assert.Contains("VoucherEntries.js", pageHtml);
        Assert.Contains("voucherEntryModal", pageHtml);
        Assert.Contains("voucherEntryForm", pageHtml);
        Assert.Contains("voucherLineRows", pageHtml);
        Assert.Contains("data-can-create=\"true\"", pageHtml);
        Assert.Contains("data-can-update=\"true\"", pageHtml);
        Assert.Contains("data-can-delete=\"true\"", pageHtml);
        Assert.Contains("href=\"/Accounts/VoucherEntries\"", pageHtml);
        Assert.Contains("data-list-url=\"/Accounts/VoucherEntries/List\"", pageHtml);
        Assert.Contains("data-accounts-url=\"/Accounts/VoucherEntries/Accounts\"", pageHtml);
        Assert.Contains("data-create-url=\"/Accounts/VoucherEntries/Create\"", pageHtml);
        Assert.Contains("data-update-url=\"/Accounts/VoucherEntries/Update/__id__\"", pageHtml);
        Assert.Contains("data-delete-url=\"/Accounts/VoucherEntries/Delete/__id__\"", pageHtml);

        var accounts = await GetAccountsAsync(client);
        var cash = accounts.First(account => account.GetProperty("code").GetString() == "1100");
        var capital = accounts.First(account => account.GetProperty("code").GetString() == "3100");
        var revenue = accounts.First(account => account.GetProperty("code").GetString() == "4100");
        var cashId = cash.GetProperty("id").GetGuid();
        var capitalId = capital.GetProperty("id").GetGuid();
        var revenueId = revenue.GetProperty("id").GetGuid();

        var seededList = await GetVouchersAsync(client);
        Assert.NotEmpty(seededList);
        var seeded = seededList.First(voucher => voucher.GetProperty("status").GetInt32() == 1);
        Assert.StartsWith("VCH-", seeded.GetProperty("voucherNumber").GetString());
        Assert.Equal(2500m, seeded.GetProperty("totalDebit").GetDecimal());
        Assert.Equal(2, seeded.GetProperty("lineCount").GetInt32());

        using var seededDetail = JsonDocument.Parse(
            await client.GetStringAsync($"/Accounts/VoucherEntries/Get/{seeded.GetProperty("id").GetGuid()}"));
        Assert.Equal(2, seededDetail.RootElement.GetProperty("lines").GetArrayLength());
        Assert.Equal("1100", seededDetail.RootElement.GetProperty("lines")[0].GetProperty("accountCode").GetString());

        var token = await GetAntiforgeryTokenAsync(client, "/Accounts/VoucherEntries");

        var unbalanced = await client.PostAsync(
            "/Accounts/VoucherEntries/Create",
            Form(new Dictionary<string, string>
            {
                ["VoucherDate"] = "2026-12-18",
                ["VoucherType"] = "1",
                ["Status"] = "0",
                ["Lines[0].AccountId"] = cashId.ToString(),
                ["Lines[0].DebitAmount"] = "100",
                ["Lines[1].AccountId"] = capitalId.ToString(),
                ["Lines[1].CreditAmount"] = "90",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, unbalanced.StatusCode);
        var unbalancedBody = await unbalanced.Content.ReadAsStringAsync();
        Assert.Contains("Total debits must equal total credits", unbalancedBody);

        var bothSides = await client.PostAsync(
            "/Accounts/VoucherEntries/Create",
            Form(new Dictionary<string, string>
            {
                ["VoucherDate"] = "2026-12-18",
                ["VoucherType"] = "1",
                ["Status"] = "0",
                ["Lines[0].AccountId"] = cashId.ToString(),
                ["Lines[0].DebitAmount"] = "100",
                ["Lines[0].CreditAmount"] = "100",
                ["Lines[1].AccountId"] = capitalId.ToString(),
                ["Lines[1].CreditAmount"] = "100",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, bothSides.StatusCode);
        Assert.Contains("either a debit or a credit", await bothSides.Content.ReadAsStringAsync());

        var create = await client.PostAsync(
            "/Accounts/VoucherEntries/Create",
            Form(new Dictionary<string, string>
            {
                ["VoucherDate"] = "2026-12-18",
                ["VoucherType"] = "1",
                ["Status"] = "0",
                ["Reference"] = "TEST-REF",
                ["Notes"] = "Test voucher entry",
                ["Lines[0].AccountId"] = cashId.ToString(),
                ["Lines[0].Description"] = "Cash received",
                ["Lines[0].DebitAmount"] = "125.50",
                ["Lines[1].AccountId"] = capitalId.ToString(),
                ["Lines[1].Description"] = "Owner contribution",
                ["Lines[1].CreditAmount"] = "125.50",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var created = createJson.RootElement.GetProperty("data");
        var createdId = created.GetProperty("id").GetGuid();
        Assert.StartsWith("VCH-", created.GetProperty("voucherNumber").GetString());
        Assert.Equal("Journal", created.GetProperty("voucherTypeLabel").GetString());
        Assert.Equal("Draft", created.GetProperty("statusLabel").GetString());
        Assert.Equal(125.50m, created.GetProperty("totalDebit").GetDecimal());
        Assert.Equal(125.50m, created.GetProperty("totalCredit").GetDecimal());
        Assert.Equal(2, created.GetProperty("lines").GetArrayLength());
        Assert.Equal("1100", created.GetProperty("lines")[0].GetProperty("accountCode").GetString());
        Assert.Equal("Cash and Cash Equivalents", created.GetProperty("lines")[0].GetProperty("accountName").GetString());

        var update = await client.PostAsync(
            $"/Accounts/VoucherEntries/Update/{createdId}",
            Form(new Dictionary<string, string>
            {
                ["VoucherDate"] = "2026-12-19",
                ["VoucherType"] = "3",
                ["Status"] = "0",
                ["Reference"] = "TEST-REF-2",
                ["Notes"] = "Updated voucher",
                ["Lines[0].AccountId"] = cashId.ToString(),
                ["Lines[0].DebitAmount"] = "500",
                ["Lines[1].AccountId"] = capitalId.ToString(),
                ["Lines[1].CreditAmount"] = "100",
                ["Lines[2].AccountId"] = revenueId.ToString(),
                ["Lines[2].CreditAmount"] = "400",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        using var updated = JsonDocument.Parse(
            await client.GetStringAsync($"/Accounts/VoucherEntries/Get/{createdId}"));
        Assert.Equal("Receipt", updated.RootElement.GetProperty("voucherTypeLabel").GetString());
        Assert.Equal("TEST-REF-2", updated.RootElement.GetProperty("reference").GetString());
        Assert.Equal(500m, updated.RootElement.GetProperty("totalDebit").GetDecimal());
        Assert.Equal(3, updated.RootElement.GetProperty("lines").GetArrayLength());

        var post = await client.PostAsync(
            $"/Accounts/VoucherEntries/Update/{createdId}",
            Form(new Dictionary<string, string>
            {
                ["VoucherDate"] = "2026-12-19",
                ["VoucherType"] = "3",
                ["Status"] = "1",
                ["Reference"] = "TEST-REF-2",
                ["Lines[0].AccountId"] = cashId.ToString(),
                ["Lines[0].DebitAmount"] = "500",
                ["Lines[1].AccountId"] = capitalId.ToString(),
                ["Lines[1].CreditAmount"] = "100",
                ["Lines[2].AccountId"] = revenueId.ToString(),
                ["Lines[2].CreditAmount"] = "400",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, post.StatusCode);

        var lockedUpdate = await client.PostAsync(
            $"/Accounts/VoucherEntries/Update/{createdId}",
            Form(new Dictionary<string, string>
            {
                ["VoucherDate"] = "2026-12-20",
                ["VoucherType"] = "3",
                ["Status"] = "0",
                ["Lines[0].AccountId"] = cashId.ToString(),
                ["Lines[0].DebitAmount"] = "600",
                ["Lines[1].AccountId"] = capitalId.ToString(),
                ["Lines[1].CreditAmount"] = "600",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, lockedUpdate.StatusCode);
        Assert.Contains("Posted vouchers cannot be edited", await lockedUpdate.Content.ReadAsStringAsync());

        var lockedDelete = await client.PostAsync(
            $"/Accounts/VoucherEntries/Delete/{createdId}",
            Form(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.BadRequest, lockedDelete.StatusCode);
        Assert.Contains("Posted vouchers cannot be deleted", await lockedDelete.Content.ReadAsStringAsync());

        var draftCreate = await client.PostAsync(
            "/Accounts/VoucherEntries/Create",
            Form(new Dictionary<string, string>
            {
                ["VoucherDate"] = "2026-12-21",
                ["VoucherType"] = "2",
                ["Status"] = "0",
                ["Lines[0].AccountId"] = cashId.ToString(),
                ["Lines[0].DebitAmount"] = "75",
                ["Lines[1].AccountId"] = capitalId.ToString(),
                ["Lines[1].CreditAmount"] = "75",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, draftCreate.StatusCode);
        using var draftJson = JsonDocument.Parse(await draftCreate.Content.ReadAsStringAsync());
        var draftId = draftJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var delete = await client.PostAsync(
            $"/Accounts/VoucherEntries/Delete/{draftId}",
            Form(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/Accounts/VoucherEntries/Get/{draftId}")).StatusCode);
        var afterDelete = await GetVouchersAsync(client);
        Assert.DoesNotContain(afterDelete, voucher => voucher.GetProperty("id").GetGuid() == draftId);

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        var globexList = await GetVouchersAsync(globexClient);
        Assert.DoesNotContain(globexList, voucher => voucher.GetProperty("id").GetGuid() == createdId);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await globexClient.GetAsync($"/Accounts/VoucherEntries/Get/{createdId}")).StatusCode);

        var globexPageToken = await GetAntiforgeryTokenAsync(globexClient, "/Accounts/VoucherEntries");
        var foreignAccount = await globexClient.PostAsync(
            "/Accounts/VoucherEntries/Create",
            Form(new Dictionary<string, string>
            {
                ["VoucherDate"] = "2026-12-18",
                ["VoucherType"] = "1",
                ["Status"] = "0",
                ["Lines[0].AccountId"] = cashId.ToString(),
                ["Lines[0].DebitAmount"] = "100",
                ["Lines[1].AccountId"] = capitalId.ToString(),
                ["Lines[1].CreditAmount"] = "100",
                ["__RequestVerificationToken"] = globexPageToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, foreignAccount.StatusCode);
        Assert.Contains("chart of accounts", await foreignAccount.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Read_only_user_can_view_but_not_modify_voucher_entries()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var pageResponse = await client.GetAsync("/Accounts/VoucherEntries");
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("id=\"VoucherEntriesGrid\"", pageHtml);
        Assert.Contains("data-can-create=\"false\"", pageHtml);
        Assert.Contains("data-can-update=\"false\"", pageHtml);
        Assert.Contains("data-can-delete=\"false\"", pageHtml);

        var list = await GetVouchersAsync(client);
        Assert.NotEmpty(list);

        var token = await GetAntiforgeryTokenAsync(client, "/Accounts/VoucherEntries");
        var create = await client.PostAsync(
            "/Accounts/VoucherEntries/Create",
            Form(new Dictionary<string, string>
            {
                ["VoucherDate"] = "2026-12-18",
                ["VoucherType"] = "1",
                ["Status"] = "0",
                ["Lines[0].AccountId"] = Guid.NewGuid().ToString(),
                ["Lines[0].DebitAmount"] = "10",
                ["Lines[1].AccountId"] = Guid.NewGuid().ToString(),
                ["Lines[1].CreditAmount"] = "10",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);
        Assert.Contains("AccessDenied", create.Headers.Location?.OriginalString ?? string.Empty);

        var update = await client.PostAsync(
            $"/Accounts/VoucherEntries/Update/{Guid.NewGuid()}",
            Form(new Dictionary<string, string>
            {
                ["VoucherDate"] = "2026-12-18",
                ["VoucherType"] = "1",
                ["Status"] = "0",
                ["Lines[0].AccountId"] = Guid.NewGuid().ToString(),
                ["Lines[0].DebitAmount"] = "10",
                ["Lines[1].AccountId"] = Guid.NewGuid().ToString(),
                ["Lines[1].CreditAmount"] = "10",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.Redirect, update.StatusCode);
        Assert.Contains("AccessDenied", update.Headers.Location?.OriginalString ?? string.Empty);

        var delete = await client.PostAsync(
            $"/Accounts/VoucherEntries/Delete/{Guid.NewGuid()}",
            Form(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.Redirect, delete.StatusCode);
        Assert.Contains("AccessDenied", delete.Headers.Location?.OriginalString ?? string.Empty);
    }

    private static FormUrlEncodedContent Form(Dictionary<string, string> values) => new(values);

    private static async Task<List<JsonElement>> GetAccountsAsync(HttpClient client)
    {
        using var document = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/VoucherEntries/Accounts"));
        return document.RootElement.EnumerateArray().Select(element => element.Clone()).ToList();
    }

    private static async Task<List<JsonElement>> GetVouchersAsync(HttpClient client)
    {
        using var document = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/VoucherEntries/List"));
        return document.RootElement.EnumerateArray().Select(element => element.Clone()).ToList();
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
