using MultiTERP.Application.Accounts;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Shared.Enums;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class TrialBalanceServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 11, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Builds_trial_balance_rows_with_balancing_debit_and_credit_balances()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var cash = AddAccount(harness, tenantId, "1100", "Cash and Cash Equivalents", AccountType.Asset);
        AddAccount(harness, tenantId, "1200", "Prepaid Rent", AccountType.Asset);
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
        await CreateVoucherAsync(voucherService, new DateTime(2026, 1, 10), VoucherStatus.Draft,
            (cash.Id, 500m, 0m, "Draft entry"),
            (revenue.Id, 0m, 500m, "Draft entry"));
        await CreateVoucherAsync(voucherService, new DateTime(2026, 3, 1), VoucherStatus.Posted,
            (cash.Id, 200m, 0m, "March sale"),
            (revenue.Id, 0m, 200m, "March sale"));

        var trialBalance = CreateService(harness, tenantId);
        var filter = new TrialBalanceFilter(new DateTime(2026, 2, 28));

        var rows = await trialBalance.GetRowsAsync(filter);
        Assert.Equal(4, rows.Count);
        Assert.Equal(new[] { "1100", "3100", "4100", "5200" }, rows.Select(row => row.AccountCode));
        Assert.DoesNotContain(rows, row => row.AccountCode == "1200");

        var cashRow = rows.Single(row => row.AccountId == cash.Id);
        Assert.Equal("Cash and Cash Equivalents", cashRow.AccountName);
        Assert.Equal(AccountType.Asset, cashRow.AccountType);
        Assert.Equal("Asset", cashRow.AccountTypeLabel);
        Assert.Equal("Debit", cashRow.NormalBalance);
        Assert.Equal(1300m, cashRow.TotalDebit);
        Assert.Equal(100m, cashRow.TotalCredit);
        Assert.Equal(1200m, cashRow.DebitBalance);
        Assert.Equal(0m, cashRow.CreditBalance);

        var capitalRow = rows.Single(row => row.AccountId == capital.Id);
        Assert.Equal("Equity", capitalRow.AccountTypeLabel);
        Assert.Equal("Credit", capitalRow.NormalBalance);
        Assert.Equal(0m, capitalRow.TotalDebit);
        Assert.Equal(1000m, capitalRow.TotalCredit);
        Assert.Equal(0m, capitalRow.DebitBalance);
        Assert.Equal(1000m, capitalRow.CreditBalance);

        var revenueRow = rows.Single(row => row.AccountId == revenue.Id);
        Assert.Equal("Revenue", revenueRow.AccountTypeLabel);
        Assert.Equal("Credit", revenueRow.NormalBalance);
        Assert.Equal(300m, revenueRow.TotalCredit);
        Assert.Equal(300m, revenueRow.CreditBalance);

        var expenseRow = rows.Single(row => row.AccountId == expense.Id);
        Assert.Equal("Expense", expenseRow.AccountTypeLabel);
        Assert.Equal("Debit", expenseRow.NormalBalance);
        Assert.Equal(100m, expenseRow.TotalDebit);
        Assert.Equal(100m, expenseRow.DebitBalance);

        var summary = await trialBalance.GetSummaryAsync(filter);
        Assert.Equal(4, summary.AccountCount);
        Assert.Equal(3, summary.VoucherCount);
        Assert.Equal(1400m, summary.TotalDebit);
        Assert.Equal(1400m, summary.TotalCredit);
        Assert.Equal(1300m, summary.TotalDebitBalance);
        Assert.Equal(1300m, summary.TotalCreditBalance);
        Assert.Equal(0m, summary.Difference);
        Assert.True(summary.IsBalanced);
        Assert.Equal(new DateTime(2026, 2, 28), summary.AsOfDate);
        Assert.Contains("as of 2026-02-28", summary.Insight);
        Assert.Contains("1,300.00", summary.Insight);
        Assert.Contains("the trial balance is balanced", summary.Insight);

        var page = await trialBalance.GetPageAsync(filter);
        Assert.Equal(4, page.Rows.Count);
        Assert.Equal(new DateTime(2026, 2, 28), page.AsOfDate);
        Assert.Equal(summary, page.Summary);

        var januaryRows = await trialBalance.GetRowsAsync(new TrialBalanceFilter(new DateTime(2026, 1, 31)));
        Assert.Equal(2, januaryRows.Count);
        var januaryCash = januaryRows.Single(row => row.AccountId == cash.Id);
        Assert.Equal(1000m, januaryCash.TotalDebit);
        Assert.Equal(0m, januaryCash.TotalCredit);
        Assert.Equal(1000m, januaryCash.DebitBalance);
        Assert.DoesNotContain(januaryRows, row => row.AccountId == revenue.Id);

        var januarySummary = await trialBalance.GetSummaryAsync(new TrialBalanceFilter(new DateTime(2026, 1, 31)));
        Assert.Equal(2, januarySummary.AccountCount);
        Assert.Equal(1, januarySummary.VoucherCount);
        Assert.Equal(1000m, januarySummary.TotalDebit);
        Assert.Equal(1000m, januarySummary.TotalCredit);
        Assert.True(januarySummary.IsBalanced);
        Assert.Equal(new DateTime(2026, 1, 31), januarySummary.AsOfDate);

        var allRows = await trialBalance.GetRowsAsync(new TrialBalanceFilter(null));
        var allSummary = await trialBalance.GetSummaryAsync(new TrialBalanceFilter(null));
        Assert.Equal(4, allRows.Count);
        Assert.Equal(4, allSummary.VoucherCount);
        Assert.Null(allSummary.AsOfDate);
        Assert.Equal(1600m, allSummary.TotalDebit);
        Assert.Equal(1600m, allSummary.TotalCredit);
        Assert.Equal(1500m, allSummary.TotalDebitBalance);
        Assert.Equal(1500m, allSummary.TotalCreditBalance);
        Assert.Equal(0m, allSummary.Difference);
        Assert.True(allSummary.IsBalanced);

        var cashAll = allRows.Single(row => row.AccountId == cash.Id);
        Assert.Equal(1500m, cashAll.TotalDebit);
        Assert.Equal(100m, cashAll.TotalCredit);
        Assert.Equal(1400m, cashAll.DebitBalance);

        var emptySummary = await trialBalance.GetSummaryAsync(new TrialBalanceFilter(new DateTime(2025, 12, 31)));
        Assert.Equal(0, emptySummary.AccountCount);
        Assert.Equal(0, emptySummary.VoucherCount);
        Assert.Equal(0m, emptySummary.TotalDebit);
        Assert.Equal(0m, emptySummary.TotalCredit);
        Assert.Equal(0m, emptySummary.TotalDebitBalance);
        Assert.Equal(0m, emptySummary.TotalCreditBalance);
        Assert.Equal(0m, emptySummary.Difference);
        Assert.True(emptySummary.IsBalanced);
        Assert.Equal(new DateTime(2025, 12, 31), emptySummary.AsOfDate);
        Assert.Contains("No posted ledger balances as of 2025-12-31", emptySummary.Insight);

        var emptyRows = await trialBalance.GetRowsAsync(new TrialBalanceFilter(new DateTime(2025, 12, 31)));
        Assert.Empty(emptyRows);
    }

    [Fact]
    public async Task Includes_zero_balance_accounts_with_posted_debit_and_credit_activity()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var cash = AddAccount(harness, tenantId, "1100", "Cash", AccountType.Asset);
        var capital = AddAccount(harness, tenantId, "3100", "Capital", AccountType.Equity);
        var expense = AddAccount(harness, tenantId, "5100", "Rent", AccountType.Expense);
        await harness.Db.SaveChangesAsync();

        var voucherService = CreateVoucherService(harness, tenantId, userId);
        await CreateVoucherAsync(voucherService, new DateTime(2026, 5, 1), VoucherStatus.Posted,
            (cash.Id, 200m, 0m, "Funding"),
            (capital.Id, 0m, 200m, "Funding"));
        await CreateVoucherAsync(voucherService, new DateTime(2026, 5, 2), VoucherStatus.Posted,
            (expense.Id, 200m, 0m, "Rent"),
            (cash.Id, 0m, 200m, "Rent"));

        var trialBalance = CreateService(harness, tenantId);
        var rows = await trialBalance.GetRowsAsync(new TrialBalanceFilter(null));

        Assert.Equal(3, rows.Count);
        var cashRow = rows.Single(row => row.AccountId == cash.Id);
        Assert.Equal(200m, cashRow.TotalDebit);
        Assert.Equal(200m, cashRow.TotalCredit);
        Assert.Equal(0m, cashRow.DebitBalance);
        Assert.Equal(0m, cashRow.CreditBalance);

        var summary = await trialBalance.GetSummaryAsync(new TrialBalanceFilter(null));
        Assert.Equal(3, summary.AccountCount);
        Assert.Equal(2, summary.VoucherCount);
        Assert.Equal(400m, summary.TotalDebit);
        Assert.Equal(400m, summary.TotalCredit);
        Assert.Equal(200m, summary.TotalDebitBalance);
        Assert.Equal(200m, summary.TotalCreditBalance);
        Assert.Equal(0m, summary.Difference);
        Assert.True(summary.IsBalanced);
    }

    [Fact]
    public async Task Isolates_trial_balance_rows_and_summaries_between_tenants()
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
        await harness.Db.SaveChangesAsync();
        var acmeVouchers = CreateVoucherService(harness, acmeId, acmeUserId);
        await CreateVoucherAsync(acmeVouchers, new DateTime(2026, 4, 1), VoucherStatus.Posted,
            (acmeCash.Id, 900m, 0m, "Acme funding"),
            (acmeCapital.Id, 0m, 900m, "Acme funding"));

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexCash = AddAccount(harness, globexId, "1100", "Globex Cash", AccountType.Asset);
        var globexCapital = AddAccount(harness, globexId, "3100", "Globex Capital", AccountType.Equity);
        await harness.Db.SaveChangesAsync();
        var globexVouchers = CreateVoucherService(harness, globexId, globexUserId);
        await CreateVoucherAsync(globexVouchers, new DateTime(2026, 4, 2), VoucherStatus.Posted,
            (globexCash.Id, 450m, 0m, "Globex funding"),
            (globexCapital.Id, 0m, 450m, "Globex funding"));

        var globexTrialBalance = CreateService(harness, globexId);
        var globexRows = await globexTrialBalance.GetRowsAsync(new TrialBalanceFilter(null));
        Assert.Equal(2, globexRows.Count);
        Assert.All(globexRows, row => Assert.Contains("Globex", row.AccountName));
        Assert.DoesNotContain(globexRows, row => row.AccountId == acmeCash.Id || row.AccountId == acmeCapital.Id);
        var globexCashRow = globexRows.Single(row => row.AccountId == globexCash.Id);
        Assert.Equal(450m, globexCashRow.DebitBalance);

        var globexSummary = await globexTrialBalance.GetSummaryAsync(new TrialBalanceFilter(null));
        Assert.Equal(2, globexSummary.AccountCount);
        Assert.Equal(1, globexSummary.VoucherCount);
        Assert.Equal(450m, globexSummary.TotalDebit);
        Assert.Equal(450m, globexSummary.TotalCredit);
        Assert.Equal(450m, globexSummary.TotalDebitBalance);
        Assert.Equal(450m, globexSummary.TotalCreditBalance);
        Assert.True(globexSummary.IsBalanced);

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeTrialBalance = CreateService(harness, acmeId);
        var acmeRows = await acmeTrialBalance.GetRowsAsync(new TrialBalanceFilter(null));
        Assert.Equal(2, acmeRows.Count);
        Assert.All(acmeRows, row => Assert.Contains("Acme", row.AccountName));
        Assert.DoesNotContain(acmeRows, row => row.AccountId == globexCash.Id || row.AccountId == globexCapital.Id);
        var acmeSummary = await acmeTrialBalance.GetSummaryAsync(new TrialBalanceFilter(null));
        Assert.Equal(2, acmeSummary.AccountCount);
        Assert.Equal(1, acmeSummary.VoucherCount);
        Assert.Equal(900m, acmeSummary.TotalDebit);
        Assert.Equal(900m, acmeSummary.TotalCredit);
        Assert.True(acmeSummary.IsBalanced);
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

    private static TrialBalanceService CreateService(TestHarness harness, Guid tenantId) =>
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
