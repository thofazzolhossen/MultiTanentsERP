using MultiTERP.Application.Accounts;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Shared.Enums;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class VoucherEntriesServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Creates_balanced_voucher_with_numbered_lines_and_summary()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.AddUser(userId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");

        var cash = AddAccount(harness, tenantId, "1100", "Cash", AccountType.Asset);
        var capital = AddAccount(harness, tenantId, "3100", "Owner's Capital", AccountType.Equity);
        await harness.Db.SaveChangesAsync();

        var service = CreateService(harness, tenantId, userId);

        var created = await service.CreateAsync(new VoucherRequest
        {
            VoucherType = VoucherType.Journal,
            Status = VoucherStatus.Draft,
            VoucherDate = Now.Date,
            Reference = "  OPEN-1  ",
            Notes = "  Opening capital  ",
            Lines =
            [
                new VoucherLineRequest
                {
                    AccountId = cash.Id,
                    Description = "  Cash introduced  ",
                    DebitAmount = 1500.555m,
                    CreditAmount = 0
                },
                new VoucherLineRequest
                {
                    AccountId = capital.Id,
                    Description = "Owner capital",
                    DebitAmount = 0,
                    CreditAmount = 1500.555m
                }
            ]
        });

        Assert.Equal("VCH-2026-0001", created.VoucherNumber);
        Assert.Equal(VoucherType.Journal, created.VoucherType);
        Assert.Equal("Journal", created.VoucherTypeLabel);
        Assert.Equal(VoucherStatus.Draft, created.Status);
        Assert.Equal("Draft", created.StatusLabel);
        Assert.Equal("OPEN-1", created.Reference);
        Assert.Equal("Opening capital", created.Notes);
        Assert.Equal(1500.56m, created.TotalDebit);
        Assert.Equal(1500.56m, created.TotalCredit);
        Assert.Equal("Test User", created.CreatedBy);
        Assert.Equal(2, created.Lines.Count);

        var debitLine = created.Lines[0];
        Assert.Equal(1, debitLine.Position);
        Assert.Equal(cash.Id, debitLine.AccountId);
        Assert.Equal("1100", debitLine.AccountCode);
        Assert.Equal("Cash", debitLine.AccountName);
        Assert.Equal(AccountType.Asset, debitLine.AccountType);
        Assert.Equal("Cash introduced", debitLine.Description);
        Assert.Equal(1500.56m, debitLine.DebitAmount);
        Assert.Equal(0m, debitLine.CreditAmount);

        var creditLine = created.Lines[1];
        Assert.Equal(2, creditLine.Position);
        Assert.Equal(capital.Id, creditLine.AccountId);
        Assert.Equal("Credit", creditLine.AccountType.GetNormalBalance());

        var second = await service.CreateAsync(new VoucherRequest
        {
            VoucherType = VoucherType.Payment,
            Status = VoucherStatus.Posted,
            VoucherDate = Now.Date.AddDays(1),
            Lines =
            [
                new VoucherLineRequest { AccountId = capital.Id, DebitAmount = 50m },
                new VoucherLineRequest { AccountId = cash.Id, CreditAmount = 50m }
            ]
        });
        Assert.Equal("VCH-2026-0002", second.VoucherNumber);

        var list = await service.GetAllAsync();
        Assert.Equal(2, list.Count);
        Assert.Equal("VCH-2026-0002", list[0].VoucherNumber);
        Assert.Equal(2, list[0].LineCount);

        var page = await service.GetPageAsync();
        Assert.Equal(2, page.Summary.VoucherCount);
        Assert.Equal(1, page.Summary.DraftCount);
        Assert.Equal(1, page.Summary.PostedCount);
        Assert.Equal(1550.56m, page.Summary.TotalValue);
        Assert.Contains("2 vouchers", page.Summary.Insight);
        Assert.Equal(2, page.Accounts.Count);
        Assert.Equal(Now.Date, page.DefaultVoucherDate);
    }

    [Fact]
    public async Task Rejects_invalid_lines_accounts_and_unbalanced_vouchers()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.AddTenant(otherTenantId, "globex");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var cash = AddAccount(harness, tenantId, "1100", "Cash", AccountType.Asset);
        var inactive = AddAccount(harness, tenantId, "1200", "Dormant Bank", AccountType.Asset, isActive: false);
        var expense = AddAccount(harness, tenantId, "5100", "Expenses", AccountType.Expense);
        var foreign = AddAccount(harness, otherTenantId, "1100", "Foreign Cash", AccountType.Asset);
        await harness.Db.SaveChangesAsync();

        var service = CreateService(harness, tenantId, userId);

        async Task AssertInvalid(VoucherRequest request, string expected)
        {
            var exception = await Assert.ThrowsAsync<ValidationAppException>(() => service.CreateAsync(request));
            Assert.Contains(expected, string.Join(" ", exception.Errors), StringComparison.OrdinalIgnoreCase);
        }

        await AssertInvalid(
            new VoucherRequest
            {
                VoucherDate = Now.Date,
                Lines = [new VoucherLineRequest { AccountId = cash.Id, DebitAmount = 100m }]
            },
            "at least two");

        await AssertInvalid(
            new VoucherRequest
            {
                VoucherDate = Now.Date,
                Lines =
                [
                    new VoucherLineRequest { AccountId = cash.Id, DebitAmount = 100m },
                    new VoucherLineRequest { AccountId = expense.Id, CreditAmount = 90m }
                ]
            },
            "Total debits must equal total credits");

        await AssertInvalid(
            new VoucherRequest
            {
                VoucherDate = Now.Date,
                Lines =
                [
                    new VoucherLineRequest { AccountId = cash.Id, DebitAmount = 100m, CreditAmount = 100m },
                    new VoucherLineRequest { AccountId = expense.Id, CreditAmount = 100m }
                ]
            },
            "either a debit or a credit");

        await AssertInvalid(
            new VoucherRequest
            {
                VoucherDate = Now.Date,
                Lines =
                [
                    new VoucherLineRequest { AccountId = cash.Id },
                    new VoucherLineRequest { AccountId = expense.Id }
                ]
            },
            "either a debit or a credit");

        await AssertInvalid(
            new VoucherRequest
            {
                VoucherDate = Now.Date,
                Lines =
                [
                    new VoucherLineRequest { AccountId = cash.Id, DebitAmount = -10m },
                    new VoucherLineRequest { AccountId = expense.Id, CreditAmount = 10m }
                ]
            },
            "cannot be negative");

        await AssertInvalid(
            new VoucherRequest
            {
                VoucherDate = Now.Date,
                Lines =
                [
                    new VoucherLineRequest { AccountId = inactive.Id, DebitAmount = 100m },
                    new VoucherLineRequest { AccountId = expense.Id, CreditAmount = 100m }
                ]
            },
            "active ledger accounts");

        await AssertInvalid(
            new VoucherRequest
            {
                VoucherDate = Now.Date,
                Lines =
                [
                    new VoucherLineRequest { AccountId = foreign.Id, DebitAmount = 100m },
                    new VoucherLineRequest { AccountId = expense.Id, CreditAmount = 100m }
                ]
            },
            "chart of accounts");

        Assert.Empty(await service.GetAllAsync());
    }

    [Fact]
    public async Task Updates_and_deletes_drafts_but_locks_posted_vouchers()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var cash = AddAccount(harness, tenantId, "1100", "Cash", AccountType.Asset);
        var expense = AddAccount(harness, tenantId, "5100", "Expenses", AccountType.Expense);
        var capital = AddAccount(harness, tenantId, "3100", "Capital", AccountType.Equity);
        await harness.Db.SaveChangesAsync();

        var service = CreateService(harness, tenantId, userId);
        var draft = await service.CreateAsync(new VoucherRequest
        {
            VoucherDate = Now.Date,
            Status = VoucherStatus.Draft,
            Lines =
            [
                new VoucherLineRequest { AccountId = cash.Id, DebitAmount = 100m },
                new VoucherLineRequest { AccountId = capital.Id, CreditAmount = 100m }
            ]
        });

        await service.UpdateAsync(draft.Id, new VoucherRequest
        {
            VoucherDate = Now.Date.AddDays(2),
            VoucherType = VoucherType.Receipt,
            Status = VoucherStatus.Draft,
            Reference = "UPDATED",
            Lines =
            [
                new VoucherLineRequest { AccountId = cash.Id, DebitAmount = 300m },
                new VoucherLineRequest { AccountId = capital.Id, CreditAmount = 100m },
                new VoucherLineRequest { AccountId = expense.Id, CreditAmount = 200m }
            ]
        });

        var updated = await service.GetAsync(draft.Id);
        Assert.NotNull(updated);
        Assert.Equal("UPDATED", updated!.Reference);
        Assert.Equal(VoucherType.Receipt, updated.VoucherType);
        Assert.Equal(300m, updated.TotalDebit);
        Assert.Equal(300m, updated.TotalCredit);
        Assert.Equal(3, updated.Lines.Count);
        Assert.Equal(Now, updated.LastModificationTime);

        var posted = await service.CreateAsync(new VoucherRequest
        {
            VoucherDate = Now.Date,
            Status = VoucherStatus.Posted,
            Lines =
            [
                new VoucherLineRequest { AccountId = cash.Id, DebitAmount = 50m },
                new VoucherLineRequest { AccountId = capital.Id, CreditAmount = 50m }
            ]
        });

        var updatePosted = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.UpdateAsync(posted.Id, new VoucherRequest
            {
                VoucherDate = Now.Date,
                Status = VoucherStatus.Posted,
                Lines =
                [
                    new VoucherLineRequest { AccountId = cash.Id, DebitAmount = 60m },
                    new VoucherLineRequest { AccountId = capital.Id, CreditAmount = 60m }
                ]
            }));
        Assert.Contains("Posted vouchers cannot be edited", string.Join(" ", updatePosted.Errors));

        var deletePosted = await Assert.ThrowsAsync<ValidationAppException>(() => service.DeleteAsync(posted.Id));
        Assert.Contains("Posted vouchers cannot be deleted", string.Join(" ", deletePosted.Errors));

        await service.DeleteAsync(draft.Id);
        Assert.Null(await service.GetAsync(draft.Id));
        Assert.Single(await service.GetAllAsync());

        var replacement = await service.CreateAsync(new VoucherRequest
        {
            VoucherDate = Now.Date,
            Lines =
            [
                new VoucherLineRequest { AccountId = cash.Id, DebitAmount = 25m },
                new VoucherLineRequest { AccountId = capital.Id, CreditAmount = 25m }
            ]
        });
        Assert.Equal("VCH-2026-0003", replacement.VoucherNumber);
    }

    [Fact]
    public async Task Isolates_vouchers_and_accounts_between_tenants()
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
        var globexCash = AddAccount(harness, globexId, "1100", "Globex Cash", AccountType.Asset);
        var globexCapital = AddAccount(harness, globexId, "3100", "Globex Capital", AccountType.Equity);
        await harness.Db.SaveChangesAsync();

        var acmeService = CreateService(harness, acmeId, acmeUserId);
        var acmeVoucher = await acmeService.CreateAsync(new VoucherRequest
        {
            VoucherDate = Now.Date,
            Lines =
            [
                new VoucherLineRequest { AccountId = acmeCash.Id, DebitAmount = 200m },
                new VoucherLineRequest { AccountId = acmeCapital.Id, CreditAmount = 200m }
            ]
        });

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexService = CreateService(harness, globexId, globexUserId);

        Assert.Null(await globexService.GetAsync(acmeVoucher.Id));
        Assert.Empty(await globexService.GetAllAsync());
        Assert.Equal(0, (await globexService.GetPageAsync()).Summary.VoucherCount);
        Assert.Equal(2, (await globexService.GetAccountsAsync()).Count);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            globexService.UpdateAsync(acmeVoucher.Id, new VoucherRequest
            {
                VoucherDate = Now.Date,
                Lines =
                [
                    new VoucherLineRequest { AccountId = globexCash.Id, DebitAmount = 10m },
                    new VoucherLineRequest { AccountId = globexCapital.Id, CreditAmount = 10m }
                ]
            }));
        await Assert.ThrowsAsync<NotFoundException>(() => globexService.DeleteAsync(acmeVoucher.Id));

        var foreignAccount = await Assert.ThrowsAsync<ValidationAppException>(() =>
            globexService.CreateAsync(new VoucherRequest
            {
                VoucherDate = Now.Date,
                Lines =
                [
                    new VoucherLineRequest { AccountId = acmeCash.Id, DebitAmount = 100m },
                    new VoucherLineRequest { AccountId = globexCapital.Id, CreditAmount = 100m }
                ]
            }));
        Assert.Contains("chart of accounts", string.Join(" ", foreignAccount.Errors));

        var globexVoucher = await globexService.CreateAsync(new VoucherRequest
        {
            VoucherDate = Now.Date,
            Lines =
            [
                new VoucherLineRequest { AccountId = globexCash.Id, DebitAmount = 75m },
                new VoucherLineRequest { AccountId = globexCapital.Id, CreditAmount = 75m }
            ]
        });

        Assert.Equal("VCH-2026-0001", globexVoucher.VoucherNumber);
        Assert.Single(await globexService.GetAllAsync());

        harness.TenantContext.SetTenant(acmeId, "acme");
        Assert.Single(await acmeService.GetAllAsync());
        Assert.Equal(acmeVoucher.Id, (await acmeService.GetAllAsync())[0].Id);
    }

    [Fact]
    public void Validator_rejects_malformed_requests_and_accepts_balanced_vouchers()
    {
        var validator = new VoucherRequestValidator();
        var accountId = Guid.NewGuid();

        var valid = validator.Validate(new VoucherRequest
        {
            VoucherDate = Now.Date,
            VoucherType = VoucherType.Journal,
            Status = VoucherStatus.Draft,
            Lines =
            [
                new VoucherLineRequest { AccountId = accountId, DebitAmount = 100m },
                new VoucherLineRequest { AccountId = Guid.NewGuid(), CreditAmount = 100m }
            ]
        });
        Assert.True(valid.IsValid);

        var invalid = validator.Validate(new VoucherRequest
        {
            VoucherDate = default,
            VoucherType = (VoucherType)99,
            Status = (VoucherStatus)99,
            Reference = new string('R', 101),
            Notes = new string('N', 2001),
            Lines =
            [
                new VoucherLineRequest { AccountId = Guid.Empty, DebitAmount = 100m, CreditAmount = 100m }
            ]
        });
        Assert.False(invalid.IsValid);
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(VoucherRequest.VoucherDate));
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(VoucherRequest.VoucherType));
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(VoucherRequest.Status));
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(VoucherRequest.Reference));
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(VoucherRequest.Notes));
        Assert.Contains(invalid.Errors, error => error.ErrorMessage.Contains("either a debit or a credit"));

        var unbalanced = validator.Validate(new VoucherRequest
        {
            VoucherDate = Now.Date,
            Lines =
            [
                new VoucherLineRequest { AccountId = accountId, DebitAmount = 100m },
                new VoucherLineRequest { AccountId = Guid.NewGuid(), CreditAmount = 90m }
            ]
        });
        Assert.False(unbalanced.IsValid);
        Assert.Contains(unbalanced.Errors, error => error.ErrorMessage.Contains("Total debits must equal total credits"));
    }

    private static ChartOfAccount AddAccount(
        TestHarness harness,
        Guid tenantId,
        string code,
        string name,
        AccountType type,
        bool isActive = true)
    {
        var account = new ChartOfAccount
        {
            TenantId = tenantId,
            Code = code,
            Name = name,
            AccountType = type,
            IsActive = isActive,
            CreationTime = Now,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        harness.Db.ChartOfAccounts.Add(account);
        return account;
    }

    private static VoucherEntriesService CreateService(TestHarness harness, Guid tenantId, Guid userId) =>
        new(harness.Db, new FakeCurrentUser(userId, tenantId), new FixedClock(Now));

    private sealed class FakeCurrentUser(Guid? userId, Guid? tenantId) : ICurrentUserService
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
