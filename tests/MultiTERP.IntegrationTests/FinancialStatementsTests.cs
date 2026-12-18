using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class FinancialStatementsTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public FinancialStatementsTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Tenant_admin_can_view_financial_statements_and_drafts_stay_out()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var pageResponse = await client.GetAsync("/Accounts/FinancialStatements");
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("id=\"FinancialStatementsPage\"", pageHtml);
        Assert.Contains("id=\"IncomeStatementGrid\"", pageHtml);
        Assert.Contains("id=\"BalanceSheetGrid\"", pageHtml);
        Assert.Contains("FinancialStatements.js", pageHtml);
        Assert.Contains("id=\"fsFromDate\"", pageHtml);
        Assert.Contains("id=\"fsToDate\"", pageHtml);
        Assert.Contains("href=\"/Accounts/FinancialStatements\"", pageHtml);
        Assert.Contains("data-income-statement-url=\"/Accounts/FinancialStatements/IncomeStatement\"", pageHtml);
        Assert.Contains("data-balance-sheet-url=\"/Accounts/FinancialStatements/BalanceSheet\"", pageHtml);
        Assert.Contains("data-summary-url=\"/Accounts/FinancialStatements/Summary\"", pageHtml);
        Assert.Contains("id=\"fsTotalRevenue\"", pageHtml);
        Assert.Contains("id=\"fsTotalExpenses\"", pageHtml);
        Assert.Contains("id=\"fsNetIncome\"", pageHtml);
        Assert.Contains("2,500.00", pageHtml);
        Assert.Contains("Balance sheet balanced", pageHtml);

        var accounts = await GetAccountsAsync(client);
        var acmeAccountIds = accounts
            .Select(account => account.GetProperty("id").GetGuid())
            .ToHashSet();
        var cashId = accounts.First(account => account.GetProperty("code").GetString() == "1100").GetProperty("id").GetGuid();
        var revenueId = accounts.First(account => account.GetProperty("code").GetString() == "4100").GetProperty("id").GetGuid();
        var expenseId = accounts.First(account => account.GetProperty("code").GetString() == "5200").GetProperty("id").GetGuid();

        var today = DateTime.UtcNow.Date;
        var revenueDate = today.AddDays(-5);
        var expenseDate = today.AddDays(-4);
        var draftDate = today.AddDays(-3);
        var fromDate = today.AddDays(-10).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var toDate = today.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var voucherToken = await GetAntiforgeryTokenAsync(client, "/Accounts/VoucherEntries");
        var revenueVoucher = await PostVoucherAsync(
            client,
            voucherToken,
            revenueDate,
            status: 1,
            (cashId, 300m, 0m, "Cash sale"),
            (revenueId, 0m, 300m, "Sales revenue"));
        Assert.Equal(HttpStatusCode.OK, revenueVoucher.StatusCode);

        var expenseVoucher = await PostVoucherAsync(
            client,
            voucherToken,
            expenseDate,
            status: 1,
            (expenseId, 100m, 0m, "Operating expense"),
            (cashId, 0m, 100m, "Cash paid"));
        Assert.Equal(HttpStatusCode.OK, expenseVoucher.StatusCode);

        var draftVoucher = await PostVoucherAsync(
            client,
            voucherToken,
            draftDate,
            status: 0,
            (cashId, 999m, 0m, "Draft entry"),
            (revenueId, 0m, 999m, "Draft entry"));
        Assert.Equal(HttpStatusCode.OK, draftVoucher.StatusCode);
        using var draftJson = JsonDocument.Parse(await draftVoucher.Content.ReadAsStringAsync());
        Assert.True(draftJson.RootElement.GetProperty("success").GetBoolean());

        var filterQuery = $"?fromDate={fromDate}&toDate={toDate}";

        using var incomeDoc = JsonDocument.Parse(
            await client.GetStringAsync($"/Accounts/FinancialStatements/IncomeStatement{filterQuery}"));
        var income = incomeDoc.RootElement;
        Assert.StartsWith(fromDate, income.GetProperty("fromDate").GetString());
        Assert.StartsWith(toDate, income.GetProperty("toDate").GetString());
        Assert.Equal(300m, income.GetProperty("totalRevenue").GetDecimal());
        Assert.Equal(100m, income.GetProperty("totalExpenses").GetDecimal());
        Assert.Equal(200m, income.GetProperty("netIncome").GetDecimal());
        Assert.Equal("Net profit", income.GetProperty("netIncomeLabel").GetString());
        Assert.True(income.GetProperty("isProfit").GetBoolean());
        Assert.Contains("net profit 200.00", income.GetProperty("insight").GetString());
        Assert.Contains("from " + fromDate + " to " + toDate, income.GetProperty("insight").GetString());

        var revenueLines = income.GetProperty("revenueLines").EnumerateArray().ToList();
        var revenueLine = Assert.Single(revenueLines);
        Assert.Equal(revenueId, revenueLine.GetProperty("accountId").GetGuid());
        Assert.Equal("4100", revenueLine.GetProperty("accountCode").GetString());
        Assert.Equal("Sales Revenue", revenueLine.GetProperty("accountName").GetString());
        Assert.Equal(4, revenueLine.GetProperty("accountType").GetInt32());
        Assert.Equal("Revenue", revenueLine.GetProperty("accountTypeLabel").GetString());
        Assert.Equal(300m, revenueLine.GetProperty("amount").GetDecimal());
        Assert.DoesNotContain(revenueLines, line => line.GetProperty("amount").GetDecimal() == 999m);

        var expenseLines = income.GetProperty("expenseLines").EnumerateArray().ToList();
        var expenseLine = Assert.Single(expenseLines);
        Assert.Equal(expenseId, expenseLine.GetProperty("accountId").GetGuid());
        Assert.Equal("5200", expenseLine.GetProperty("accountCode").GetString());
        Assert.Equal("Operating Expenses", expenseLine.GetProperty("accountName").GetString());
        Assert.Equal(5, expenseLine.GetProperty("accountType").GetInt32());
        Assert.Equal("Expense", expenseLine.GetProperty("accountTypeLabel").GetString());
        Assert.Equal(100m, expenseLine.GetProperty("amount").GetDecimal());

        using var balanceDoc = JsonDocument.Parse(
            await client.GetStringAsync($"/Accounts/FinancialStatements/BalanceSheet{filterQuery}"));
        var balance = balanceDoc.RootElement;
        Assert.StartsWith(toDate, balance.GetProperty("asOfDate").GetString());
        var assetLines = balance.GetProperty("assetLines").EnumerateArray().ToList();
        var assetLine = Assert.Single(assetLines);
        Assert.Equal(cashId, assetLine.GetProperty("accountId").GetGuid());
        Assert.Equal("1100", assetLine.GetProperty("accountCode").GetString());
        Assert.Equal("Cash and Cash Equivalents", assetLine.GetProperty("accountName").GetString());
        Assert.Equal(200m, assetLine.GetProperty("amount").GetDecimal());
        Assert.Empty(balance.GetProperty("liabilityLines").EnumerateArray());
        Assert.Empty(balance.GetProperty("equityLines").EnumerateArray());
        Assert.Equal(200m, balance.GetProperty("currentEarnings").GetDecimal());
        Assert.Equal(200m, balance.GetProperty("totalAssets").GetDecimal());
        Assert.Equal(0m, balance.GetProperty("totalLiabilities").GetDecimal());
        Assert.Equal(200m, balance.GetProperty("totalEquity").GetDecimal());
        Assert.Equal(200m, balance.GetProperty("totalLiabilitiesAndEquity").GetDecimal());
        Assert.Equal(0m, balance.GetProperty("difference").GetDecimal());
        Assert.True(balance.GetProperty("isBalanced").GetBoolean());
        Assert.Contains("as of " + toDate, balance.GetProperty("insight").GetString());
        Assert.Contains("the balance sheet balances", balance.GetProperty("insight").GetString());

        using var summaryDoc = JsonDocument.Parse(
            await client.GetStringAsync($"/Accounts/FinancialStatements/Summary{filterQuery}"));
        var summary = summaryDoc.RootElement;
        Assert.StartsWith(fromDate, summary.GetProperty("fromDate").GetString());
        Assert.StartsWith(toDate, summary.GetProperty("toDate").GetString());
        Assert.Equal(1, summary.GetProperty("revenueAccountCount").GetInt32());
        Assert.Equal(1, summary.GetProperty("expenseAccountCount").GetInt32());
        Assert.Equal(1, summary.GetProperty("assetAccountCount").GetInt32());
        Assert.Equal(0, summary.GetProperty("liabilityAccountCount").GetInt32());
        Assert.Equal(0, summary.GetProperty("equityAccountCount").GetInt32());
        Assert.Equal(2, summary.GetProperty("periodVoucherCount").GetInt32());
        Assert.Equal(2, summary.GetProperty("postedVoucherCount").GetInt32());
        Assert.Equal(300m, summary.GetProperty("totalRevenue").GetDecimal());
        Assert.Equal(100m, summary.GetProperty("totalExpenses").GetDecimal());
        Assert.Equal(200m, summary.GetProperty("netIncome").GetDecimal());
        Assert.Equal("Net profit", summary.GetProperty("netIncomeLabel").GetString());
        Assert.True(summary.GetProperty("isProfit").GetBoolean());
        Assert.Equal(200m, summary.GetProperty("currentEarnings").GetDecimal());
        Assert.Equal(200m, summary.GetProperty("totalAssets").GetDecimal());
        Assert.Equal(200m, summary.GetProperty("totalEquity").GetDecimal());
        Assert.Equal(200m, summary.GetProperty("totalLiabilitiesAndEquity").GetDecimal());
        Assert.Equal(0m, summary.GetProperty("difference").GetDecimal());
        Assert.True(summary.GetProperty("isBalanced").GetBoolean());
        Assert.Contains("Income statement from " + fromDate + " to " + toDate, summary.GetProperty("insight").GetString());
        Assert.Contains("net profit 200.00", summary.GetProperty("insight").GetString());
        Assert.Contains("the balance sheet balances", summary.GetProperty("insight").GetString());

        var filteredPageResponse = await client.GetAsync($"/Accounts/FinancialStatements{filterQuery}");
        var filteredPageHtml = await filteredPageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, filteredPageResponse.StatusCode);
        Assert.Contains($"value=\"{fromDate}\"", filteredPageHtml);
        Assert.Contains($"value=\"{toDate}\"", filteredPageHtml);
        Assert.Contains($"{fromDate} to {toDate}", filteredPageHtml);
        Assert.Contains($"As of {toDate}", filteredPageHtml);
        Assert.Contains("200.00", filteredPageHtml);
        Assert.Contains("Net profit", filteredPageHtml);
        Assert.Contains("Balance sheet balanced", filteredPageHtml);

        using var allTimeBalanceDoc = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/FinancialStatements/BalanceSheet"));
        var allTimeBalance = allTimeBalanceDoc.RootElement;
        Assert.Equal(JsonValueKind.Null, allTimeBalance.GetProperty("asOfDate").ValueKind);
        var allTimeCash = allTimeBalance
            .GetProperty("assetLines")
            .EnumerateArray()
            .Single(line => line.GetProperty("accountCode").GetString() == "1100");
        Assert.Equal(2700m, allTimeCash.GetProperty("amount").GetDecimal());
        var allTimeCapital = allTimeBalance
            .GetProperty("equityLines")
            .EnumerateArray()
            .Single(line => line.GetProperty("accountCode").GetString() == "3100");
        Assert.Equal(2500m, allTimeCapital.GetProperty("amount").GetDecimal());
        Assert.Equal(200m, allTimeBalance.GetProperty("currentEarnings").GetDecimal());
        Assert.Equal(2700m, allTimeBalance.GetProperty("totalAssets").GetDecimal());
        Assert.Equal(0m, allTimeBalance.GetProperty("totalLiabilities").GetDecimal());
        Assert.Equal(2700m, allTimeBalance.GetProperty("totalEquity").GetDecimal());
        Assert.Equal(2700m, allTimeBalance.GetProperty("totalLiabilitiesAndEquity").GetDecimal());
        Assert.Equal(0m, allTimeBalance.GetProperty("difference").GetDecimal());
        Assert.True(allTimeBalance.GetProperty("isBalanced").GetBoolean());

        using var allTimeSummaryDoc = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/FinancialStatements/Summary"));
        var allTimeSummary = allTimeSummaryDoc.RootElement;
        Assert.Equal(3, allTimeSummary.GetProperty("periodVoucherCount").GetInt32());
        Assert.Equal(3, allTimeSummary.GetProperty("postedVoucherCount").GetInt32());
        Assert.Equal(2700m, allTimeSummary.GetProperty("totalAssets").GetDecimal());
        Assert.Equal(2700m, allTimeSummary.GetProperty("totalEquity").GetDecimal());
        Assert.True(allTimeSummary.GetProperty("isBalanced").GetBoolean());

        var invalidPageResponse = await client.GetAsync(
            "/Accounts/FinancialStatements?fromDate=2026-12-20&toDate=2026-12-01");
        var invalidPageHtml = await invalidPageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, invalidPageResponse.StatusCode);
        Assert.Contains("id=\"FinancialStatementsPage\"", invalidPageHtml);
        Assert.Contains("From date cannot be after to date.", invalidPageHtml);

        var invalidIncome = await client.GetAsync(
            "/Accounts/FinancialStatements/IncomeStatement?fromDate=2026-12-20&toDate=2026-12-01");
        Assert.Equal(HttpStatusCode.BadRequest, invalidIncome.StatusCode);
        Assert.Contains("From date cannot be after to date.", await invalidIncome.Content.ReadAsStringAsync());
        var invalidBalance = await client.GetAsync(
            "/Accounts/FinancialStatements/BalanceSheet?fromDate=2026-12-20&toDate=2026-12-01");
        Assert.Equal(HttpStatusCode.BadRequest, invalidBalance.StatusCode);
        Assert.Contains("From date cannot be after to date.", await invalidBalance.Content.ReadAsStringAsync());
        var invalidSummary = await client.GetAsync(
            "/Accounts/FinancialStatements/Summary?fromDate=2026-12-20&toDate=2026-12-01");
        Assert.Equal(HttpStatusCode.BadRequest, invalidSummary.StatusCode);
        Assert.Contains("From date cannot be after to date.", await invalidSummary.Content.ReadAsStringAsync());

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        var globexPageResponse = await globexClient.GetAsync("/Accounts/FinancialStatements");
        Assert.Equal(HttpStatusCode.OK, globexPageResponse.StatusCode);

        using var globexIncomeDoc = JsonDocument.Parse(
            await globexClient.GetStringAsync("/Accounts/FinancialStatements/IncomeStatement"));
        var globexIncome = globexIncomeDoc.RootElement;
        Assert.Empty(globexIncome.GetProperty("revenueLines").EnumerateArray());
        Assert.Empty(globexIncome.GetProperty("expenseLines").EnumerateArray());
        Assert.Equal(0m, globexIncome.GetProperty("totalRevenue").GetDecimal());
        Assert.Equal(0m, globexIncome.GetProperty("totalExpenses").GetDecimal());
        Assert.Equal(0m, globexIncome.GetProperty("netIncome").GetDecimal());

        using var globexBalanceDoc = JsonDocument.Parse(
            await globexClient.GetStringAsync("/Accounts/FinancialStatements/BalanceSheet"));
        var globexBalance = globexBalanceDoc.RootElement;
        var globexCash = Assert.Single(globexBalance.GetProperty("assetLines").EnumerateArray());
        Assert.Equal(2500m, globexCash.GetProperty("amount").GetDecimal());
        Assert.DoesNotContain(globexCash.GetProperty("accountId").GetGuid(), acmeAccountIds);
        var globexCapital = Assert.Single(globexBalance.GetProperty("equityLines").EnumerateArray());
        Assert.Equal(2500m, globexCapital.GetProperty("amount").GetDecimal());
        Assert.DoesNotContain(globexCapital.GetProperty("accountId").GetGuid(), acmeAccountIds);
        Assert.Equal(2500m, globexBalance.GetProperty("totalAssets").GetDecimal());
        Assert.Equal(2500m, globexBalance.GetProperty("totalEquity").GetDecimal());
        Assert.Equal(0m, globexBalance.GetProperty("currentEarnings").GetDecimal());
        Assert.Equal(2500m, globexBalance.GetProperty("totalLiabilitiesAndEquity").GetDecimal());
        Assert.Equal(0m, globexBalance.GetProperty("difference").GetDecimal());
        Assert.True(globexBalance.GetProperty("isBalanced").GetBoolean());

        using var globexSummaryDoc = JsonDocument.Parse(
            await globexClient.GetStringAsync("/Accounts/FinancialStatements/Summary"));
        var globexSummary = globexSummaryDoc.RootElement;
        Assert.Equal(1, globexSummary.GetProperty("periodVoucherCount").GetInt32());
        Assert.Equal(1, globexSummary.GetProperty("postedVoucherCount").GetInt32());
        Assert.Equal(0m, globexSummary.GetProperty("totalRevenue").GetDecimal());
        Assert.Equal(2500m, globexSummary.GetProperty("totalAssets").GetDecimal());
        Assert.Equal(2500m, globexSummary.GetProperty("totalEquity").GetDecimal());
        Assert.True(globexSummary.GetProperty("isBalanced").GetBoolean());
    }

    [Fact]
    public async Task Read_only_user_can_view_financial_statements()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var pageResponse = await client.GetAsync("/Accounts/FinancialStatements");
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("id=\"FinancialStatementsPage\"", pageHtml);
        Assert.Contains("id=\"IncomeStatementGrid\"", pageHtml);
        Assert.Contains("id=\"BalanceSheetGrid\"", pageHtml);
        Assert.Contains("FinancialStatements.js", pageHtml);
        Assert.Contains("id=\"fsFromDate\"", pageHtml);
        Assert.Contains("id=\"fsToDate\"", pageHtml);
        Assert.Contains("href=\"/Accounts/FinancialStatements\"", pageHtml);

        using var incomeDoc = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/FinancialStatements/IncomeStatement"));
        Assert.Equal(JsonValueKind.Array, incomeDoc.RootElement.GetProperty("revenueLines").ValueKind);
        Assert.Equal(JsonValueKind.Array, incomeDoc.RootElement.GetProperty("expenseLines").ValueKind);
        Assert.True(incomeDoc.RootElement.TryGetProperty("netIncome", out _));

        using var balanceDoc = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/FinancialStatements/BalanceSheet"));
        Assert.True(balanceDoc.RootElement.GetProperty("isBalanced").GetBoolean());
        Assert.True(balanceDoc.RootElement.GetProperty("totalAssets").GetDecimal() >= 2500m);

        using var summaryDoc = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/FinancialStatements/Summary"));
        Assert.True(summaryDoc.RootElement.GetProperty("isBalanced").GetBoolean());
        Assert.True(summaryDoc.RootElement.GetProperty("postedVoucherCount").GetInt32() >= 1);
    }

    private static async Task<HttpResponseMessage> PostVoucherAsync(
        HttpClient client,
        string token,
        DateTime voucherDate,
        int status,
        params (Guid AccountId, decimal Debit, decimal Credit, string Description)[] lines)
    {
        var values = new Dictionary<string, string>
        {
            ["VoucherDate"] = voucherDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["VoucherType"] = "1",
            ["Status"] = status.ToString(CultureInfo.InvariantCulture),
            ["Reference"] = "FS-TEST",
            ["__RequestVerificationToken"] = token
        };

        for (var index = 0; index < lines.Length; index++)
        {
            values[$"Lines[{index}].AccountId"] = lines[index].AccountId.ToString();
            values[$"Lines[{index}].Description"] = lines[index].Description;
            values[$"Lines[{index}].DebitAmount"] = lines[index].Debit.ToString(CultureInfo.InvariantCulture);
            values[$"Lines[{index}].CreditAmount"] = lines[index].Credit.ToString(CultureInfo.InvariantCulture);
        }

        return await client.PostAsync("/Accounts/VoucherEntries/Create", new FormUrlEncodedContent(values));
    }

    private static async Task<List<JsonElement>> GetAccountsAsync(HttpClient client)
    {
        using var document = JsonDocument.Parse(
            await client.GetStringAsync("/Accounts/ChartOfAccounts/List"));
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
