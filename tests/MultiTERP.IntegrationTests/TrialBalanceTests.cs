using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class TrialBalanceTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public TrialBalanceTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Tenant_admin_can_view_trial_balance_and_drafts_stay_out()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var pageResponse = await client.GetAsync("/Accounts/TrialBalance");
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("id=\"TrialBalancePage\"", pageHtml);
        Assert.Contains("id=\"TrialBalanceGrid\"", pageHtml);
        Assert.Contains("TrialBalance.js", pageHtml);
        Assert.Contains("id=\"trialBalanceAsOf\"", pageHtml);
        Assert.Contains("href=\"/Pages?module=Accounts\"", pageHtml);
        Assert.Contains("data-rows-url=\"/Accounts/TrialBalance/Rows\"", pageHtml);
        Assert.Contains("data-summary-url=\"/Accounts/TrialBalance/Summary\"", pageHtml);
        Assert.Contains("id=\"trialBalanceTotalDebitBalances\"", pageHtml);
        Assert.Contains("2,500.00", pageHtml);
        Assert.Contains("Trial balance balanced", pageHtml);

        var rows = await GetRowsAsync(client, "/Accounts/TrialBalance/Rows");
        Assert.Equal(2, rows.Count);
        var acmeRowAccountIds = rows
            .Select(row => row.GetProperty("accountId").GetGuid())
            .ToHashSet();

        var cashRow = rows.Single(row => row.GetProperty("accountCode").GetString() == "1100");
        Assert.Equal("Cash and Cash Equivalents", cashRow.GetProperty("accountName").GetString());
        Assert.Equal(1, cashRow.GetProperty("accountType").GetInt32());
        Assert.Equal("Asset", cashRow.GetProperty("accountTypeLabel").GetString());
        Assert.Equal("Debit", cashRow.GetProperty("normalBalance").GetString());
        Assert.Equal(2500m, cashRow.GetProperty("totalDebit").GetDecimal());
        Assert.Equal(0m, cashRow.GetProperty("totalCredit").GetDecimal());
        Assert.Equal(2500m, cashRow.GetProperty("debitBalance").GetDecimal());
        Assert.Equal(0m, cashRow.GetProperty("creditBalance").GetDecimal());

        var capitalRow = rows.Single(row => row.GetProperty("accountCode").GetString() == "3100");
        Assert.Equal("Equity", capitalRow.GetProperty("accountTypeLabel").GetString());
        Assert.Equal("Credit", capitalRow.GetProperty("normalBalance").GetString());
        Assert.Equal(0m, capitalRow.GetProperty("totalDebit").GetDecimal());
        Assert.Equal(2500m, capitalRow.GetProperty("totalCredit").GetDecimal());
        Assert.Equal(0m, capitalRow.GetProperty("debitBalance").GetDecimal());
        Assert.Equal(2500m, capitalRow.GetProperty("creditBalance").GetDecimal());

        using var summary = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/TrialBalance/Summary"));
        Assert.Equal(2, summary.RootElement.GetProperty("accountCount").GetInt32());
        Assert.Equal(1, summary.RootElement.GetProperty("voucherCount").GetInt32());
        Assert.Equal(2500m, summary.RootElement.GetProperty("totalDebit").GetDecimal());
        Assert.Equal(2500m, summary.RootElement.GetProperty("totalCredit").GetDecimal());
        Assert.Equal(2500m, summary.RootElement.GetProperty("totalDebitBalance").GetDecimal());
        Assert.Equal(2500m, summary.RootElement.GetProperty("totalCreditBalance").GetDecimal());
        Assert.Equal(0m, summary.RootElement.GetProperty("difference").GetDecimal());
        Assert.True(summary.RootElement.GetProperty("isBalanced").GetBoolean());
        Assert.Equal(JsonValueKind.Null, summary.RootElement.GetProperty("asOfDate").ValueKind);
        Assert.Contains("the trial balance is balanced", summary.RootElement.GetProperty("insight").GetString());

        var oldRows = await GetRowsAsync(
            client,
            "/Accounts/TrialBalance/Rows?asOfDate=2000-01-01");
        Assert.Empty(oldRows);
        using var oldSummary = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/TrialBalance/Summary?asOfDate=2000-01-01"));
        Assert.Equal(0, oldSummary.RootElement.GetProperty("accountCount").GetInt32());
        Assert.Equal(0, oldSummary.RootElement.GetProperty("voucherCount").GetInt32());
        Assert.Equal(0m, oldSummary.RootElement.GetProperty("totalDebitBalance").GetDecimal());
        Assert.Equal(0m, oldSummary.RootElement.GetProperty("difference").GetDecimal());
        Assert.True(oldSummary.RootElement.GetProperty("isBalanced").GetBoolean());
        Assert.Equal("2000-01-01", oldSummary.RootElement.GetProperty("asOfDate").GetString()![..10]);
        Assert.Contains("No posted ledger balances", oldSummary.RootElement.GetProperty("insight").GetString());

        var futureRows = await GetRowsAsync(
            client,
            "/Accounts/TrialBalance/Rows?asOfDate=2100-12-31");
        Assert.Equal(2, futureRows.Count);
        using var futureSummary = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/TrialBalance/Summary?asOfDate=2100-12-31"));
        Assert.Equal(2, futureSummary.RootElement.GetProperty("accountCount").GetInt32());
        Assert.Equal(2500m, futureSummary.RootElement.GetProperty("totalDebitBalance").GetDecimal());
        Assert.True(futureSummary.RootElement.GetProperty("isBalanced").GetBoolean());

        var oldPageResponse = await client.GetAsync("/Accounts/TrialBalance?asOfDate=2000-01-01");
        var oldPageHtml = await oldPageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, oldPageResponse.StatusCode);
        Assert.Contains("value=\"2000-01-01\"", oldPageHtml);
        Assert.Contains("No posted ledger balances", oldPageHtml);
        Assert.Contains("No posted activity", oldPageHtml);

        var accounts = await GetAccountsAsync(client);
        var cashId = accounts.First(account => account.GetProperty("code").GetString() == "1100").GetProperty("id").GetGuid();
        var revenueId = accounts.First(account => account.GetProperty("code").GetString() == "4100").GetProperty("id").GetGuid();
        var voucherToken = await GetAntiforgeryTokenAsync(client, "/Accounts/VoucherEntries");
        var draftResponse = await client.PostAsync(
            "/Accounts/VoucherEntries/Create",
            Form(new Dictionary<string, string>
            {
                ["VoucherDate"] = "2026-12-18",
                ["VoucherType"] = "1",
                ["Status"] = "0",
                ["Reference"] = "TB-DRAFT",
                ["Lines[0].AccountId"] = cashId.ToString(),
                ["Lines[0].DebitAmount"] = "999",
                ["Lines[1].AccountId"] = revenueId.ToString(),
                ["Lines[1].CreditAmount"] = "999",
                ["__RequestVerificationToken"] = voucherToken
            }));
        Assert.Equal(HttpStatusCode.OK, draftResponse.StatusCode);
        using var draftJson = JsonDocument.Parse(await draftResponse.Content.ReadAsStringAsync());
        var draftVoucherId = draftJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, draftVoucherId);

        var rowsAfterDraft = await GetRowsAsync(client, "/Accounts/TrialBalance/Rows");
        Assert.Equal(2, rowsAfterDraft.Count);
        var cashAfterDraft = rowsAfterDraft.Single(row => row.GetProperty("accountCode").GetString() == "1100");
        Assert.Equal(2500m, cashAfterDraft.GetProperty("totalDebit").GetDecimal());
        Assert.Equal(2500m, cashAfterDraft.GetProperty("debitBalance").GetDecimal());
        Assert.DoesNotContain(rowsAfterDraft, row => row.GetProperty("totalDebit").GetDecimal() == 999m);

        using var summaryAfterDraft = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/TrialBalance/Summary"));
        Assert.Equal(2, summaryAfterDraft.RootElement.GetProperty("accountCount").GetInt32());
        Assert.Equal(1, summaryAfterDraft.RootElement.GetProperty("voucherCount").GetInt32());
        Assert.Equal(2500m, summaryAfterDraft.RootElement.GetProperty("totalDebit").GetDecimal());
        Assert.Equal(2500m, summaryAfterDraft.RootElement.GetProperty("totalCredit").GetDecimal());

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        var globexRows = await GetRowsAsync(globexClient, "/Accounts/TrialBalance/Rows");
        Assert.Equal(2, globexRows.Count);
        Assert.All(globexRows, row =>
            Assert.DoesNotContain(row.GetProperty("accountId").GetGuid(), acmeRowAccountIds));

        using var globexSummary = JsonDocument.Parse(
            await globexClient.GetStringAsync("/Accounts/TrialBalance/Summary"));
        Assert.Equal(2, globexSummary.RootElement.GetProperty("accountCount").GetInt32());
        Assert.Equal(1, globexSummary.RootElement.GetProperty("voucherCount").GetInt32());
        Assert.Equal(2500m, globexSummary.RootElement.GetProperty("totalDebitBalance").GetDecimal());
        Assert.Equal(2500m, globexSummary.RootElement.GetProperty("totalCreditBalance").GetDecimal());
        Assert.True(globexSummary.RootElement.GetProperty("isBalanced").GetBoolean());
    }

    [Fact]
    public async Task Read_only_user_can_view_trial_balance()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var pageResponse = await client.GetAsync("/Accounts/TrialBalance");
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("id=\"TrialBalancePage\"", pageHtml);
        Assert.Contains("id=\"TrialBalanceGrid\"", pageHtml);
        Assert.Contains("TrialBalance.js", pageHtml);
        Assert.Contains("id=\"trialBalanceAsOf\"", pageHtml);
        Assert.Contains("href=\"/Pages?module=Accounts\"", pageHtml);

        var rows = await GetRowsAsync(client, "/Accounts/TrialBalance/Rows");
        Assert.Equal(2, rows.Count);
        using var summary = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/TrialBalance/Summary"));
        Assert.Equal(2, summary.RootElement.GetProperty("accountCount").GetInt32());
        Assert.True(summary.RootElement.GetProperty("isBalanced").GetBoolean());
    }

    private static FormUrlEncodedContent Form(Dictionary<string, string> values) => new(values);

    private static async Task<List<JsonElement>> GetAccountsAsync(HttpClient client)
    {
        using var document = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/ChartOfAccounts/List"));
        return document.RootElement.EnumerateArray().Select(element => element.Clone()).ToList();
    }

    private static async Task<List<JsonElement>> GetRowsAsync(HttpClient client, string url)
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
