using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class GeneralLedgerTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public GeneralLedgerTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Tenant_admin_can_filter_general_ledger_and_drafts_stay_out()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var pageResponse = await client.GetAsync("/Accounts/GeneralLedger");
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("id=\"GeneralLedgerPage\"", pageHtml);
        Assert.Contains("id=\"GeneralLedgerGrid\"", pageHtml);
        Assert.Contains("GeneralLedger.js", pageHtml);
        Assert.Contains("id=\"ledgerAccountFilter\"", pageHtml);
        Assert.Contains("id=\"ledgerFromDate\"", pageHtml);
        Assert.Contains("id=\"ledgerToDate\"", pageHtml);
        Assert.Contains("href=\"/Accounts/GeneralLedger\"", pageHtml);
        Assert.Contains("data-entries-url=\"/Accounts/GeneralLedger/Entries\"", pageHtml);
        Assert.Contains("data-summary-url=\"/Accounts/GeneralLedger/Summary\"", pageHtml);
        Assert.Contains("1100 - Cash and Cash Equivalents", pageHtml);
        Assert.Contains("ledgerTotalDebit", pageHtml);
        Assert.Contains("2,500.00", pageHtml);

        var accounts = await GetAccountsAsync(client);
        var cashId = accounts.First(account => account.GetProperty("code").GetString() == "1100").GetProperty("id").GetGuid();
        var capitalId = accounts.First(account => account.GetProperty("code").GetString() == "3100").GetProperty("id").GetGuid();
        var revenueId = accounts.First(account => account.GetProperty("code").GetString() == "4100").GetProperty("id").GetGuid();

        var allEntries = await GetEntriesAsync(client, "/Accounts/GeneralLedger/Entries");
        Assert.Equal(2, allEntries.Count);
        var cashEntry = allEntries.First(entry => entry.GetProperty("accountCode").GetString() == "1100");
        var capitalEntry = allEntries.First(entry => entry.GetProperty("accountCode").GetString() == "3100");
        var seededVoucherId = cashEntry.GetProperty("voucherId").GetGuid();
        Assert.Equal(capitalEntry.GetProperty("voucherId").GetGuid(), seededVoucherId);
        Assert.StartsWith("VCH-", cashEntry.GetProperty("voucherNumber").GetString());
        Assert.Equal("Journal", cashEntry.GetProperty("voucherTypeLabel").GetString());
        Assert.Equal("Posted", cashEntry.GetProperty("statusLabel").GetString());
        Assert.Equal(2500m, cashEntry.GetProperty("debitAmount").GetDecimal());
        Assert.Equal(0m, cashEntry.GetProperty("creditAmount").GetDecimal());
        Assert.Equal(JsonValueKind.Null, cashEntry.GetProperty("runningBalance").ValueKind);
        Assert.Equal(2500m, capitalEntry.GetProperty("creditAmount").GetDecimal());
        Assert.Equal("Cash and Cash Equivalents", cashEntry.GetProperty("accountName").GetString());
        Assert.Equal("Asset", cashEntry.GetProperty("accountTypeLabel").GetString());

        using var allSummary = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/GeneralLedger/Summary"));
        Assert.Equal(2, allSummary.RootElement.GetProperty("entryCount").GetInt32());
        Assert.Equal(1, allSummary.RootElement.GetProperty("voucherCount").GetInt32());
        Assert.Equal(2, allSummary.RootElement.GetProperty("accountCount").GetInt32());
        Assert.Equal(2500m, allSummary.RootElement.GetProperty("totalDebit").GetDecimal());
        Assert.Equal(2500m, allSummary.RootElement.GetProperty("totalCredit").GetDecimal());
        Assert.True(allSummary.RootElement.GetProperty("isBalanced").GetBoolean());
        Assert.Equal(JsonValueKind.Null, allSummary.RootElement.GetProperty("selectedAccountId").ValueKind);

        var cashEntries = await GetEntriesAsync(
            client,
            $"/Accounts/GeneralLedger/Entries?accountId={cashId}&fromDate=2000-01-01&toDate=2100-12-31");
        Assert.Single(cashEntries);
        Assert.Equal(2500m, cashEntries[0].GetProperty("runningBalance").GetDecimal());
        Assert.Equal(0m, cashEntries[0].GetProperty("creditAmount").GetDecimal());

        using var cashSummary = JsonDocument.Parse(
            await client.GetStringAsync(
                $"/Accounts/GeneralLedger/Summary?accountId={cashId}&fromDate=2000-01-01&toDate=2100-12-31"));
        Assert.Equal("1100", cashSummary.RootElement.GetProperty("selectedAccountCode").GetString());
        Assert.Equal("Debit", cashSummary.RootElement.GetProperty("normalBalance").GetString());
        Assert.Equal(0m, cashSummary.RootElement.GetProperty("openingBalance").GetDecimal());
        Assert.Equal(2500m, cashSummary.RootElement.GetProperty("closingBalance").GetDecimal());
        Assert.Equal(1, cashSummary.RootElement.GetProperty("accountCount").GetInt32());
        Assert.False(cashSummary.RootElement.GetProperty("isBalanced").GetBoolean());

        using var capitalSummary = JsonDocument.Parse(
            await client.GetStringAsync(
                $"/Accounts/GeneralLedger/Summary?accountId={capitalId}&fromDate=2000-01-01&toDate=2100-12-31"));
        Assert.Equal("Credit", capitalSummary.RootElement.GetProperty("normalBalance").GetString());
        Assert.Equal(2500m, capitalSummary.RootElement.GetProperty("closingBalance").GetDecimal());
        Assert.Equal(2500m, capitalSummary.RootElement.GetProperty("totalCredit").GetDecimal());

        var oldEntries = await GetEntriesAsync(
            client,
            "/Accounts/GeneralLedger/Entries?fromDate=2000-01-01&toDate=2000-12-31");
        Assert.Empty(oldEntries);
        using var oldSummary = JsonDocument.Parse(
            await client.GetStringAsync(
                "/Accounts/GeneralLedger/Summary?fromDate=2000-01-01&toDate=2000-12-31"));
        Assert.Equal(0, oldSummary.RootElement.GetProperty("entryCount").GetInt32());
        Assert.Contains("No posted ledger entries", oldSummary.RootElement.GetProperty("insight").GetString());

        var voucherToken = await GetAntiforgeryTokenAsync(client, "/Accounts/VoucherEntries");
        var draftResponse = await client.PostAsync(
            "/Accounts/VoucherEntries/Create",
            Form(new Dictionary<string, string>
            {
                ["VoucherDate"] = "2026-12-18",
                ["VoucherType"] = "1",
                ["Status"] = "0",
                ["Reference"] = "GL-DRAFT",
                ["Lines[0].AccountId"] = cashId.ToString(),
                ["Lines[0].DebitAmount"] = "999",
                ["Lines[1].AccountId"] = revenueId.ToString(),
                ["Lines[1].CreditAmount"] = "999",
                ["__RequestVerificationToken"] = voucherToken
            }));
        Assert.Equal(HttpStatusCode.OK, draftResponse.StatusCode);
        using var draftJson = JsonDocument.Parse(await draftResponse.Content.ReadAsStringAsync());
        var draftVoucherId = draftJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var entriesAfterDraft = await GetEntriesAsync(
            client,
            $"/Accounts/GeneralLedger/Entries?accountId={cashId}&fromDate=2000-01-01&toDate=2100-12-31");
        Assert.Single(entriesAfterDraft);
        Assert.DoesNotContain(entriesAfterDraft, entry => entry.GetProperty("voucherId").GetGuid() == draftVoucherId);
        Assert.DoesNotContain(entriesAfterDraft, entry => entry.GetProperty("debitAmount").GetDecimal() == 999m);

        var allAfterDraft = await GetEntriesAsync(client, "/Accounts/GeneralLedger/Entries");
        Assert.Equal(2, allAfterDraft.Count);
        using var summaryAfterDraft = JsonDocument.Parse(
            await client.GetStringAsync(
                $"/Accounts/GeneralLedger/Summary?accountId={cashId}&fromDate=2000-01-01&toDate=2100-12-31"));
        Assert.Equal(2500m, summaryAfterDraft.RootElement.GetProperty("totalDebit").GetDecimal());

        var invalidEntries = await client.GetAsync(
            "/Accounts/GeneralLedger/Entries?fromDate=2026-12-20&toDate=2026-12-01");
        Assert.Equal(HttpStatusCode.BadRequest, invalidEntries.StatusCode);
        Assert.Contains("From date cannot be after to date", await invalidEntries.Content.ReadAsStringAsync());
        var invalidSummary = await client.GetAsync(
            "/Accounts/GeneralLedger/Summary?fromDate=2026-12-20&toDate=2026-12-01");
        Assert.Equal(HttpStatusCode.BadRequest, invalidSummary.StatusCode);

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        var foreignEntries = await GetEntriesAsync(
            globexClient,
            $"/Accounts/GeneralLedger/Entries?accountId={cashId}&fromDate=2000-01-01&toDate=2100-12-31");
        Assert.Empty(foreignEntries);
        using var foreignSummary = JsonDocument.Parse(
            await globexClient.GetStringAsync(
                $"/Accounts/GeneralLedger/Summary?accountId={cashId}&fromDate=2000-01-01&toDate=2100-12-31"));
        Assert.Equal(0, foreignSummary.RootElement.GetProperty("entryCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, foreignSummary.RootElement.GetProperty("selectedAccountId").ValueKind);
        Assert.Equal(JsonValueKind.Null, foreignSummary.RootElement.GetProperty("selectedAccountCode").ValueKind);
        Assert.Equal(0m, foreignSummary.RootElement.GetProperty("totalDebit").GetDecimal());

        var globexEntries = await GetEntriesAsync(globexClient, "/Accounts/GeneralLedger/Entries");
        Assert.Equal(2, globexEntries.Count);
        Assert.DoesNotContain(globexEntries, entry => entry.GetProperty("voucherId").GetGuid() == seededVoucherId);
        Assert.DoesNotContain(globexEntries, entry => entry.GetProperty("voucherId").GetGuid() == draftVoucherId);
    }

    [Fact]
    public async Task Read_only_user_can_view_general_ledger()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var pageResponse = await client.GetAsync("/Accounts/GeneralLedger");
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("id=\"GeneralLedgerGrid\"", pageHtml);
        Assert.Contains("GeneralLedger.js", pageHtml);
        Assert.Contains("href=\"/Accounts/GeneralLedger\"", pageHtml);
        Assert.Contains("id=\"ledgerAccountFilter\"", pageHtml);

        var entries = await GetEntriesAsync(client, "/Accounts/GeneralLedger/Entries");
        Assert.NotEmpty(entries);
        using var summary = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/GeneralLedger/Summary"));
        Assert.True(summary.RootElement.GetProperty("entryCount").GetInt32() >= 2);
    }

    private static FormUrlEncodedContent Form(Dictionary<string, string> values) => new(values);

    private static async Task<List<JsonElement>> GetAccountsAsync(HttpClient client)
    {
        using var document = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/ChartOfAccounts/List"));
        return document.RootElement.EnumerateArray().Select(element => element.Clone()).ToList();
    }

    private static async Task<List<JsonElement>> GetEntriesAsync(HttpClient client, string url)
    {
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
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
