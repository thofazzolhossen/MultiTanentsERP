using MultiTERP.Application.Accounts;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Shared.Enums;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class FinancialStatementsServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 11, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Builds_income_statement_and_balanced_balance_sheet_from_posted_vouchers()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var cash = AddAccount(harness, tenantId, "1100", "Cash and Cash Equivalents", AccountType.Asset);
        AddAccount(harness, tenantId, "1200", "Prepaid Rent", AccountType.Asset);
        var payable = AddAccount(harness, tenantId, "2100", "Accounts Payable", AccountType.Liability);
        var capital = AddAccount(harness, tenantId, "3100", "Owner's Capital", AccountType.Equity);
        var revenue = AddAccount(harness, tenantId, "4100", "Sales Revenue", AccountType.Revenue);
        var expense = AddAccount(harness, tenantId, "5200", "Office Expense", AccountType.Expense);
        await harness.Db.SaveChangesAsync();

        var voucherService = CreateVoucherService(harness, tenantId, userId);
        await CreateVoucherAsync(voucherService, new DateTime(2026, 1, 5), VoucherStatus.Posted,
            (cash.Id, 1000m, 0m, "Opening cash"),
            (capital.Id, 0m, 1000m, "Opening capital"));
        await CreateVoucherAsync(voucherService, new DateTime(2026, 2, 10), VoucherStatus.Posted,
            (cash.Id, 300m, 0m, "Cash sale"),
            (revenue.Id, 0m, 300m, "Sales revenue"));
        await CreateVoucherAsync(voucherService, new DateTime(2026, 2, 15), VoucherStatus.Posted,
            (expense.Id, 100m, 0m, "Office supplies"),
            (cash.Id, 0m, 100m, "Cash paid"));
        await CreateVoucherAsync(voucherService, new DateTime(2026, 2, 18), VoucherStatus.Posted,
            (expense.Id, 50m, 0m, "Accrued utilities"),
            (payable.Id, 0m, 50m, "Utilities payable"));
        await CreateVoucherAsync(voucherService, new DateTime(2026, 2, 20), VoucherStatus.Draft,
            (cash.Id, 500m, 0m, "Draft entry"),
            (revenue.Id, 0m, 500m, "Draft entry"));
        await CreateVoucherAsync(voucherService, new DateTime(2026, 3, 1), VoucherStatus.Posted,
            (cash.Id, 200m, 0m, "March sale"),
            (revenue.Id, 0m, 200m, "March sale"));

        var statements = CreateService(harness, tenantId);
        var filter = new FinancialStatementFilter(new DateTime(2026, 1, 1), new DateTime(2026, 2, 28));

        var income = await statements.GetIncomeStatementAsync(filter);
        Assert.Equal(new DateTime(2026, 1, 1), income.FromDate);
        Assert.Equal(new DateTime(2026, 2, 28), income.ToDate);
        Assert.Single(income.RevenueLines);
        Assert.Single(income.ExpenseLines);

        var revenueLine = income.RevenueLines[0];
        Assert.Equal(revenue.Id, revenueLine.AccountId);
        Assert.Equal("4100", revenueLine.AccountCode);
        Assert.Equal("Sales Revenue", revenueLine.AccountName);
        Assert.Equal(AccountType.Revenue, revenueLine.AccountType);
        Assert.Equal("Revenue", revenueLine.AccountTypeLabel);
        Assert.Equal(300m, revenueLine.Amount);

        var expenseLine = income.ExpenseLines[0];
        Assert.Equal(expense.Id, expenseLine.AccountId);
        Assert.Equal("5200", expenseLine.AccountCode);
        Assert.Equal("Office Expense", expenseLine.AccountName);
        Assert.Equal("Expense", expenseLine.AccountTypeLabel);
        Assert.Equal(150m, expenseLine.Amount);

        Assert.Equal(300m, income.TotalRevenue);
        Assert.Equal(150m, income.TotalExpenses);
        Assert.Equal(150m, income.NetIncome);
        Assert.Equal("Net profit", income.NetIncomeLabel);
        Assert.True(income.IsProfit);
        Assert.Contains("from 2026-01-01 to 2026-02-28", income.Insight);
        Assert.Contains("net profit 150.00", income.Insight);

        var balanceSheet = await statements.GetBalanceSheetAsync(filter);
        Assert.Equal(new DateTime(2026, 2, 28), balanceSheet.AsOfDate);
        var assetLine = Assert.Single(balanceSheet.AssetLines);
        Assert.Equal(cash.Id, assetLine.AccountId);
        Assert.Equal("1100", assetLine.AccountCode);
        Assert.Equal(1200m, assetLine.Amount);
        var liabilityLine = Assert.Single(balanceSheet.LiabilityLines);
        Assert.Equal(payable.Id, liabilityLine.AccountId);
        Assert.Equal(50m, liabilityLine.Amount);
        var equityLine = Assert.Single(balanceSheet.EquityLines);
        Assert.Equal(capital.Id, equityLine.AccountId);
        Assert.Equal(1000m, equityLine.Amount);
        Assert.Equal(150m, balanceSheet.CurrentEarnings);
        Assert.Equal(1200m, balanceSheet.TotalAssets);
        Assert.Equal(50m, balanceSheet.TotalLiabilities);
        Assert.Equal(1150m, balanceSheet.TotalEquity);
        Assert.Equal(1200m, balanceSheet.TotalLiabilitiesAndEquity);
        Assert.Equal(0m, balanceSheet.Difference);
        Assert.True(balanceSheet.IsBalanced);
        Assert.Contains("as of 2026-02-28", balanceSheet.Insight);
        Assert.Contains("assets 1,200.00", balanceSheet.Insight);
        Assert.Contains("the balance sheet balances", balanceSheet.Insight);

        var summary = await statements.GetSummaryAsync(filter);
        Assert.Equal(new DateTime(2026, 1, 1), summary.FromDate);
        Assert.Equal(new DateTime(2026, 2, 28), summary.ToDate);
        Assert.Equal(1, summary.RevenueAccountCount);
        Assert.Equal(1, summary.ExpenseAccountCount);
        Assert.Equal(1, summary.AssetAccountCount);
        Assert.Equal(1, summary.LiabilityAccountCount);
        Assert.Equal(1, summary.EquityAccountCount);
        Assert.Equal(4, summary.PeriodVoucherCount);
        Assert.Equal(4, summary.PostedVoucherCount);
        Assert.Equal(300m, summary.TotalRevenue);
        Assert.Equal(150m, summary.TotalExpenses);
        Assert.Equal(150m, summary.NetIncome);
        Assert.Equal("Net profit", summary.NetIncomeLabel);
        Assert.True(summary.IsProfit);
        Assert.Equal(150m, summary.CurrentEarnings);
        Assert.Equal(1200m, summary.TotalAssets);
        Assert.Equal(50m, summary.TotalLiabilities);
        Assert.Equal(1150m, summary.TotalEquity);
        Assert.Equal(1200m, summary.TotalLiabilitiesAndEquity);
        Assert.Equal(0m, summary.Difference);
        Assert.True(summary.IsBalanced);
        Assert.Contains("Income statement from 2026-01-01 to 2026-02-28", summary.Insight);
        Assert.Contains("net profit 150.00", summary.Insight);
        Assert.Contains("the balance sheet balances", summary.Insight);

        var page = await statements.GetPageAsync(filter);
        Assert.Equal(summary, page.Summary);
        Assert.Equal(income.TotalRevenue, page.IncomeStatement.TotalRevenue);
        Assert.Equal(income.TotalExpenses, page.IncomeStatement.TotalExpenses);
        Assert.Equal(income.NetIncome, page.IncomeStatement.NetIncome);
        Assert.Single(page.IncomeStatement.RevenueLines);
        Assert.Equal(income.Insight, page.IncomeStatement.Insight);
        Assert.Equal(balanceSheet.TotalAssets, page.BalanceSheet.TotalAssets);
        Assert.Equal(balanceSheet.TotalLiabilitiesAndEquity, page.BalanceSheet.TotalLiabilitiesAndEquity);
        Assert.True(page.BalanceSheet.IsBalanced);
        Assert.Equal(balanceSheet.Insight, page.BalanceSheet.Insight);
        Assert.Equal(new DateTime(2026, 1, 1), page.FromDate);
        Assert.Equal(new DateTime(2026, 2, 28), page.ToDate);

        var allTime = new FinancialStatementFilter(null, null);
        var allTimeIncome = await statements.GetIncomeStatementAsync(allTime);
        Assert.Equal(500m, allTimeIncome.TotalRevenue);
        Assert.Equal(150m, allTimeIncome.TotalExpenses);
        Assert.Equal(350m, allTimeIncome.NetIncome);
        Assert.True(allTimeIncome.IsProfit);

        var allTimeBalance = await statements.GetBalanceSheetAsync(allTime);
        Assert.Null(allTimeBalance.AsOfDate);
        Assert.Equal(1400m, Assert.Single(allTimeBalance.AssetLines).Amount);
        Assert.Equal(50m, Assert.Single(allTimeBalance.LiabilityLines).Amount);
        Assert.Equal(1000m, Assert.Single(allTimeBalance.EquityLines).Amount);
        Assert.Equal(350m, allTimeBalance.CurrentEarnings);
        Assert.Equal(1400m, allTimeBalance.TotalAssets);
        Assert.Equal(50m, allTimeBalance.TotalLiabilities);
        Assert.Equal(1350m, allTimeBalance.TotalEquity);
        Assert.Equal(1400m, allTimeBalance.TotalLiabilitiesAndEquity);
        Assert.Equal(0m, allTimeBalance.Difference);
        Assert.True(allTimeBalance.IsBalanced);

        var allTimeSummary = await statements.GetSummaryAsync(allTime);
        Assert.Null(allTimeSummary.FromDate);
        Assert.Null(allTimeSummary.ToDate);
        Assert.Equal(5, allTimeSummary.PeriodVoucherCount);
        Assert.Equal(5, allTimeSummary.PostedVoucherCount);
        Assert.Equal(350m, allTimeSummary.NetIncome);
        Assert.Equal(1400m, allTimeSummary.TotalAssets);

        var januaryFilter = new FinancialStatementFilter(new DateTime(2026, 1, 1), new DateTime(2026, 1, 31));
        var januaryIncome = await statements.GetIncomeStatementAsync(januaryFilter);
        Assert.Empty(januaryIncome.RevenueLines);
        Assert.Empty(januaryIncome.ExpenseLines);
        Assert.Equal(0m, januaryIncome.TotalRevenue);
        Assert.Equal(0m, januaryIncome.TotalExpenses);
        Assert.Equal(0m, januaryIncome.NetIncome);
        Assert.True(januaryIncome.IsProfit);
        Assert.Equal("Net profit", januaryIncome.NetIncomeLabel);
        Assert.Contains("No posted revenue or expense activity from 2026-01-01 to 2026-01-31", januaryIncome.Insight);

        var januaryBalance = await statements.GetBalanceSheetAsync(januaryFilter);
        Assert.Equal(1000m, Assert.Single(januaryBalance.AssetLines).Amount);
        Assert.Equal(1000m, Assert.Single(januaryBalance.EquityLines).Amount);
        Assert.Equal(0m, januaryBalance.CurrentEarnings);
        Assert.Equal(1000m, januaryBalance.TotalAssets);
        Assert.Equal(1000m, januaryBalance.TotalLiabilitiesAndEquity);
        Assert.True(januaryBalance.IsBalanced);

        var januarySummary = await statements.GetSummaryAsync(januaryFilter);
        Assert.Equal(1, januarySummary.PeriodVoucherCount);
        Assert.Equal(1, januarySummary.PostedVoucherCount);

        var lossFilter = new FinancialStatementFilter(new DateTime(2026, 2, 16), new DateTime(2026, 2, 28));
        var lossIncome = await statements.GetIncomeStatementAsync(lossFilter);
        Assert.Empty(lossIncome.RevenueLines);
        Assert.Equal(50m, Assert.Single(lossIncome.ExpenseLines).Amount);
        Assert.Equal(0m, lossIncome.TotalRevenue);
        Assert.Equal(50m, lossIncome.TotalExpenses);
        Assert.Equal(-50m, lossIncome.NetIncome);
        Assert.Equal("Net loss", lossIncome.NetIncomeLabel);
        Assert.False(lossIncome.IsProfit);
        Assert.Contains("net loss 50.00", lossIncome.Insight);

        var lossBalance = await statements.GetBalanceSheetAsync(lossFilter);
        Assert.Equal(1200m, lossBalance.TotalAssets);
        Assert.Equal(50m, lossBalance.TotalLiabilities);
        Assert.Equal(1150m, lossBalance.TotalEquity);
        Assert.Equal(150m, lossBalance.CurrentEarnings);
        Assert.True(lossBalance.IsBalanced);

        var fromOnly = new FinancialStatementFilter(new DateTime(2026, 2, 16), null);
        var fromOnlyIncome = await statements.GetIncomeStatementAsync(fromOnly);
        Assert.Equal(200m, fromOnlyIncome.TotalRevenue);
        Assert.Equal(50m, fromOnlyIncome.TotalExpenses);
        Assert.Equal(150m, fromOnlyIncome.NetIncome);
        Assert.Contains("from 2026-02-16", fromOnlyIncome.Insight);

        var fromOnlySummary = await statements.GetSummaryAsync(fromOnly);
        Assert.Equal(2, fromOnlySummary.PeriodVoucherCount);
        Assert.Equal(5, fromOnlySummary.PostedVoucherCount);

        var emptyFilter = new FinancialStatementFilter(new DateTime(2025, 1, 1), new DateTime(2025, 12, 31));
        var emptySummary = await statements.GetSummaryAsync(emptyFilter);
        Assert.Equal(0, emptySummary.PeriodVoucherCount);
        Assert.Equal(0, emptySummary.PostedVoucherCount);
        Assert.Equal(0m, emptySummary.TotalRevenue);
        Assert.Equal(0m, emptySummary.TotalExpenses);
        Assert.Equal(0m, emptySummary.NetIncome);
        Assert.Equal(0m, emptySummary.TotalAssets);
        Assert.Equal(0m, emptySummary.Difference);
        Assert.True(emptySummary.IsBalanced);
        Assert.Contains("No posted vouchers from 2025-01-01 to 2025-12-31", emptySummary.Insight);

        var emptyIncome = await statements.GetIncomeStatementAsync(emptyFilter);
        Assert.Empty(emptyIncome.RevenueLines);
        Assert.Empty(emptyIncome.ExpenseLines);
        Assert.Contains("No posted revenue or expense activity", emptyIncome.Insight);

        var emptyBalance = await statements.GetBalanceSheetAsync(emptyFilter);
        Assert.Empty(emptyBalance.AssetLines);
        Assert.Empty(emptyBalance.LiabilityLines);
        Assert.Empty(emptyBalance.EquityLines);
        Assert.Equal(0m, emptyBalance.CurrentEarnings);
        Assert.Equal(0m, emptyBalance.Difference);
        Assert.True(emptyBalance.IsBalanced);
        Assert.Contains("No posted balances as of 2025-12-31", emptyBalance.Insight);

        var invalidRange = await Assert.ThrowsAsync<ValidationAppException>(() =>
            statements.GetPageAsync(new FinancialStatementFilter(
                new DateTime(2026, 3, 1),
                new DateTime(2026, 2, 1))));
        Assert.Contains("From date cannot be after to date", string.Join(" ", invalidRange.Errors));
        await Assert.ThrowsAsync<ValidationAppException>(() =>
            statements.GetIncomeStatementAsync(new FinancialStatementFilter(
                new DateTime(2026, 3, 1),
                new DateTime(2026, 2, 1))));
        await Assert.ThrowsAsync<ValidationAppException>(() =>
            statements.GetBalanceSheetAsync(new FinancialStatementFilter(
                new DateTime(2026, 3, 1),
                new DateTime(2026, 2, 1))));
        await Assert.ThrowsAsync<ValidationAppException>(() =>
            statements.GetSummaryAsync(new FinancialStatementFilter(
                new DateTime(2026, 3, 1),
                new DateTime(2026, 2, 1))));
    }

    [Fact]
    public async Task Isolates_financial_statements_between_tenants()
    {
        await using var harness = new TestHarness();
        var acmeId = Guid.NewGuid();
        var globexId = Guid.NewGuid();
        var acmeUserId = Guid.NewGuid();
        var globexUserId = Guid.NewGuid();
        harness.AddTenant(acmeId, "acme");
        harness.AddTenant(globexId, "globex");

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeCash = AddAccount(harness, acmeId, "1100", "Acme Cash", AccountType.Asset);
        var acmeCapital = AddAccount(harness, acmeId, "3100", "Acme Capital", AccountType.Equity);
        var acmeRevenue = AddAccount(harness, acmeId, "4100", "Acme Sales", AccountType.Revenue);
        await harness.Db.SaveChangesAsync();
        var acmeVouchers = CreateVoucherService(harness, acmeId, acmeUserId);
        await CreateVoucherAsync(acmeVouchers, new DateTime(2026, 1, 5), VoucherStatus.Posted,
            (acmeCash.Id, 1000m, 0m, "Acme funding"),
            (acmeCapital.Id, 0m, 1000m, "Acme funding"));
        await CreateVoucherAsync(acmeVouchers, new DateTime(2026, 2, 10), VoucherStatus.Posted,
            (acmeCash.Id, 300m, 0m, "Acme sale"),
            (acmeRevenue.Id, 0m, 300m, "Acme sale"));

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexCash = AddAccount(harness, globexId, "1100", "Globex Cash", AccountType.Asset);
        var globexCapital = AddAccount(harness, globexId, "3100", "Globex Capital", AccountType.Equity);
        await harness.Db.SaveChangesAsync();
        var globexVouchers = CreateVoucherService(harness, globexId, globexUserId);
        await CreateVoucherAsync(globexVouchers, new DateTime(2026, 1, 6), VoucherStatus.Posted,
            (globexCash.Id, 450m, 0m, "Globex funding"),
            (globexCapital.Id, 0m, 450m, "Globex funding"));

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeStatements = CreateService(harness, acmeId);
        var acmeFilter = new FinancialStatementFilter(new DateTime(2026, 1, 1), new DateTime(2026, 2, 28));
        var acmeIncome = await acmeStatements.GetIncomeStatementAsync(acmeFilter);
        Assert.Equal(300m, acmeIncome.TotalRevenue);
        Assert.Equal("Acme Sales", Assert.Single(acmeIncome.RevenueLines).AccountName);

        var acmeBalance = await acmeStatements.GetBalanceSheetAsync(acmeFilter);
        Assert.Equal(1300m, acmeBalance.TotalAssets);
        Assert.Equal(1300m, acmeBalance.TotalEquity);
        Assert.True(acmeBalance.IsBalanced);
        Assert.All(acmeBalance.AssetLines, line => Assert.Equal(acmeCash.Id, line.AccountId));
        Assert.All(acmeBalance.EquityLines, line => Assert.Equal(acmeCapital.Id, line.AccountId));

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexStatements = CreateService(harness, globexId);
        var globexAllTime = new FinancialStatementFilter(null, null);
        var globexIncome = await globexStatements.GetIncomeStatementAsync(globexAllTime);
        Assert.Empty(globexIncome.RevenueLines);
        Assert.Empty(globexIncome.ExpenseLines);
        Assert.Equal(0m, globexIncome.TotalRevenue);
        Assert.Equal(0m, globexIncome.TotalExpenses);
        Assert.Equal(0m, globexIncome.NetIncome);

        var globexBalance = await globexStatements.GetBalanceSheetAsync(globexAllTime);
        var globexAsset = Assert.Single(globexBalance.AssetLines);
        Assert.Equal(globexCash.Id, globexAsset.AccountId);
        Assert.Equal("Globex Cash", globexAsset.AccountName);
        Assert.NotEqual(acmeCash.Id, globexAsset.AccountId);
        Assert.Equal(450m, globexBalance.TotalAssets);
        var globexEquity = Assert.Single(globexBalance.EquityLines);
        Assert.Equal(globexCapital.Id, globexEquity.AccountId);
        Assert.Equal("Globex Capital", globexEquity.AccountName);
        Assert.Equal(450m, globexBalance.TotalEquity);
        Assert.Equal(0m, globexBalance.CurrentEarnings);
        Assert.Equal(450m, globexBalance.TotalLiabilitiesAndEquity);
        Assert.Equal(0m, globexBalance.Difference);
        Assert.True(globexBalance.IsBalanced);

        var globexSummary = await globexStatements.GetSummaryAsync(globexAllTime);
        Assert.Equal(1, globexSummary.PostedVoucherCount);
        Assert.Equal(1, globexSummary.PeriodVoucherCount);
        Assert.Equal(0m, globexSummary.TotalRevenue);
        Assert.Equal(450m, globexSummary.TotalAssets);
        Assert.Equal(450m, globexSummary.TotalEquity);
        Assert.True(globexSummary.IsBalanced);
    }

    private static async Task CreateVoucherAsync(
        VoucherEntriesService service,
        DateTime voucherDate,
        VoucherStatus status,
        params (Guid AccountId, decimal Debit, decimal Credit, string Description)[] lines)
    {
        await service.CreateAsync(new VoucherRequest
        {
            VoucherType = VoucherType.Journal,
            Status = status,
            VoucherDate = voucherDate,
            Lines = lines.Select(line => new VoucherLineRequest
            {
                AccountId = line.AccountId,
                Description = line.Description,
                DebitAmount = line.Debit,
                CreditAmount = line.Credit
            }).ToList()
        });
    }

    private static ChartOfAccount AddAccount(
        TestHarness harness,
        Guid tenantId,
        string code,
        string name,
        AccountType type)
    {
        var account = new ChartOfAccount
        {
            TenantId = tenantId,
            Code = code,
            Name = name,
            AccountType = type,
            IsActive = true,
            CreationTime = Now,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        harness.Db.ChartOfAccounts.Add(account);
        return account;
    }

    private static FinancialStatementsService CreateService(TestHarness harness, Guid tenantId) =>
        new(harness.Db, new FakeCurrentUser(tenantId));

    private static VoucherEntriesService CreateVoucherService(TestHarness harness, Guid tenantId, Guid userId) =>
        new(harness.Db, new FakeCurrentUser(tenantId, userId), new FixedClock(Now));

    private sealed class FakeCurrentUser(Guid? tenantId, Guid? userId = null) : ICurrentUserService
    {
        public Guid? UserId { get; } = userId;
        public string? UserName => "accountant@example.test";
        public string? DisplayName => "Test Accountant";
        public Guid? TenantId { get; } = tenantId;
        public string? TenantSlug => "acme";
        public bool IsHost => false;
        public bool IsAuthenticated => true;
    }

    private sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }
}
