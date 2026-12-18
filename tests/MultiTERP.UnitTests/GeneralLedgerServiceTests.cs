using MultiTERP.Application.Accounts;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Shared.Enums;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class GeneralLedgerServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 11, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Builds_account_ledger_with_opening_period_and_running_balance()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var cash = AddAccount(harness, tenantId, "1100", "Cash and Cash Equivalents", AccountType.Asset);
        var capital = AddAccount(harness, tenantId, "3100", "Owner's Capital", AccountType.Equity);
        var revenue = AddAccount(harness, tenantId, "4100", "Sales Revenue", AccountType.Revenue);
        var expense = AddAccount(harness, tenantId, "5200", "Operating Expenses", AccountType.Expense);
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
        await CreateVoucherAsync(voucherService, new DateTime(2026, 2, 20), VoucherStatus.Draft,
            (cash.Id, 500m, 0m, "Draft entry"),
            (revenue.Id, 0m, 500m, "Draft entry"));
        await CreateVoucherAsync(voucherService, new DateTime(2026, 3, 1), VoucherStatus.Posted,
            (cash.Id, 200m, 0m, "March sale"),
            (revenue.Id, 0m, 200m, "March sale"));

        var ledger = CreateLedgerService(harness, tenantId);
        var cashFilter = new GeneralLedgerFilter(cash.Id, new DateTime(2026, 2, 1), new DateTime(2026, 2, 28));

        var cashEntries = await ledger.GetEntriesAsync(cashFilter);
        Assert.Equal(2, cashEntries.Count);
        Assert.Equal(new DateTime(2026, 2, 10), cashEntries[0].VoucherDate);
        Assert.Equal(300m, cashEntries[0].DebitAmount);
        Assert.Equal(0m, cashEntries[0].CreditAmount);
        Assert.Equal(1300m, cashEntries[0].RunningBalance);
        Assert.Equal("Cash sale", cashEntries[0].Description);
        Assert.Equal("1100", cashEntries[0].AccountCode);
        Assert.Equal("Cash and Cash Equivalents", cashEntries[0].AccountName);
        Assert.Equal("Asset", cashEntries[0].AccountTypeLabel);
        Assert.Equal("Journal", cashEntries[0].VoucherTypeLabel);
        Assert.Equal(new DateTime(2026, 2, 15), cashEntries[1].VoucherDate);
        Assert.Equal(100m, cashEntries[1].CreditAmount);
        Assert.Equal(1200m, cashEntries[1].RunningBalance);
        Assert.DoesNotContain(cashEntries, entry => entry.Description == "Draft entry");
        Assert.DoesNotContain(cashEntries, entry => entry.Description == "March sale");

        var cashSummary = await ledger.GetSummaryAsync(cashFilter);
        Assert.Equal(2, cashSummary.EntryCount);
        Assert.Equal(2, cashSummary.VoucherCount);
        Assert.Equal(1, cashSummary.AccountCount);
        Assert.Equal(300m, cashSummary.TotalDebit);
        Assert.Equal(100m, cashSummary.TotalCredit);
        Assert.Equal(1000m, cashSummary.OpeningBalance);
        Assert.Equal(1200m, cashSummary.ClosingBalance);
        Assert.Equal(cash.Id, cashSummary.SelectedAccountId);
        Assert.Equal("1100", cashSummary.SelectedAccountCode);
        Assert.Equal("Cash and Cash Equivalents", cashSummary.SelectedAccountName);
        Assert.Equal("Asset", cashSummary.AccountTypeLabel);
        Assert.Equal("Debit", cashSummary.NormalBalance);
        Assert.False(cashSummary.IsBalanced);
        Assert.Contains("closing balance 1,200.00", cashSummary.Insight);

        var revenueFilter = new GeneralLedgerFilter(revenue.Id, new DateTime(2026, 2, 1), new DateTime(2026, 2, 28));
        var revenueEntries = await ledger.GetEntriesAsync(revenueFilter);
        Assert.Single(revenueEntries);
        Assert.Equal(300m, revenueEntries[0].RunningBalance);
        var revenueSummary = await ledger.GetSummaryAsync(revenueFilter);
        Assert.Equal(0m, revenueSummary.OpeningBalance);
        Assert.Equal(300m, revenueSummary.ClosingBalance);
        Assert.Equal("Credit", revenueSummary.NormalBalance);
        Assert.Equal(0m, revenueSummary.TotalDebit);
        Assert.Equal(300m, revenueSummary.TotalCredit);

        var allFilter = new GeneralLedgerFilter(null, new DateTime(2026, 2, 1), new DateTime(2026, 2, 28));
        var allEntries = await ledger.GetEntriesAsync(allFilter);
        Assert.Equal(4, allEntries.Count);
        Assert.All(allEntries, entry => Assert.Null(entry.RunningBalance));
        var allSummary = await ledger.GetSummaryAsync(allFilter);
        Assert.Equal(4, allSummary.EntryCount);
        Assert.Equal(2, allSummary.VoucherCount);
        Assert.Equal(3, allSummary.AccountCount);
        Assert.Equal(400m, allSummary.TotalDebit);
        Assert.Equal(400m, allSummary.TotalCredit);
        Assert.True(allSummary.IsBalanced);
        Assert.Null(allSummary.SelectedAccountId);
        Assert.Null(allSummary.OpeningBalance);
        Assert.Null(allSummary.ClosingBalance);
        Assert.Contains("the ledger is balanced", allSummary.Insight);

        var page = await ledger.GetPageAsync(allFilter);
        Assert.Equal(4, page.Accounts.Count);
        Assert.Equal(new DateTime(2026, 2, 1), page.FromDate);
        Assert.Equal(new DateTime(2026, 2, 28), page.ToDate);

        var filteredPage = await ledger.GetPageAsync(cashFilter);
        Assert.Equal(4, filteredPage.Accounts.Count);
        Assert.Equal(cash.Id, filteredPage.AccountId);
        Assert.Equal(1200m, filteredPage.Summary.ClosingBalance);

        var invalidRange = await Assert.ThrowsAsync<ValidationAppException>(() =>
            ledger.GetEntriesAsync(new GeneralLedgerFilter(null, new DateTime(2026, 3, 1), new DateTime(2026, 2, 1))));
        Assert.Contains("From date cannot be after to date", string.Join(" ", invalidRange.Errors));

        var emptySummary = await ledger.GetSummaryAsync(
            new GeneralLedgerFilter(null, new DateTime(2025, 1, 1), new DateTime(2025, 12, 31)));
        Assert.Equal(0, emptySummary.EntryCount);
        Assert.Contains("No posted ledger entries", emptySummary.Insight);
    }

    [Fact]
    public async Task Isolates_ledger_entries_accounts_and_summaries_between_tenants()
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

        var globexLedger = CreateLedgerService(harness, globexId);

        var foreignEntries = await globexLedger.GetEntriesAsync(new GeneralLedgerFilter(acmeCash.Id, null, null));
        Assert.Empty(foreignEntries);
        var foreignSummary = await globexLedger.GetSummaryAsync(new GeneralLedgerFilter(acmeCash.Id, null, null));
        Assert.Equal(0, foreignSummary.EntryCount);
        Assert.Null(foreignSummary.SelectedAccountId);
        Assert.Null(foreignSummary.SelectedAccountName);
        Assert.Equal(0m, foreignSummary.TotalDebit);
        Assert.Equal(0m, foreignSummary.TotalCredit);

        var globexEntries = await globexLedger.GetEntriesAsync(new GeneralLedgerFilter(null, null, null));
        Assert.Equal(2, globexEntries.Count);
        Assert.All(globexEntries, entry =>
        {
            Assert.Contains("Globex", entry.AccountName);
            Assert.NotEqual(acmeCash.Id, entry.AccountId);
        });

        var globexPage = await globexLedger.GetPageAsync(new GeneralLedgerFilter(null, null, null));
        Assert.Equal(2, globexPage.Accounts.Count);
        Assert.All(globexPage.Accounts, account => Assert.Contains("Globex", account.Name));
        Assert.Equal(450m, globexPage.Summary.TotalDebit);
        Assert.Equal(450m, globexPage.Summary.TotalCredit);
        Assert.True(globexPage.Summary.IsBalanced);

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeLedger = CreateLedgerService(harness, acmeId);
        var acmeEntries = await acmeLedger.GetEntriesAsync(new GeneralLedgerFilter(null, null, null));
        Assert.Equal(2, acmeEntries.Count);
        Assert.All(acmeEntries, entry => Assert.Contains("Acme", entry.AccountName));
        Assert.Equal(900m, (await acmeLedger.GetSummaryAsync(new GeneralLedgerFilter(null, null, null))).TotalDebit);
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

    private static GeneralLedgerService CreateLedgerService(TestHarness harness, Guid tenantId) =>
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
