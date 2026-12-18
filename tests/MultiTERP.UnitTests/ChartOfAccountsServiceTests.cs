using MultiTERP.Application.Accounts;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Enums;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class ChartOfAccountsServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 9, 30, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Creates_nested_accounts_and_returns_parent_and_balance_metadata()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = CreateService(harness, tenantId, userId);

        var root = await service.CreateAsync(new ChartOfAccountRequest
        {
            Code = " 1000 ",
            Name = "Assets",
            AccountType = AccountType.Asset,
            Description = "Resources owned by the business."
        });

        Assert.Equal("1000", root.Code);
        Assert.Equal("Assets", root.Name);
        Assert.Equal("Asset", root.AccountTypeLabel);
        Assert.Equal("Debit", root.NormalBalance);
        Assert.Equal("Resources owned by the business.", root.Description);
        Assert.Equal(0, root.ChildCount);
        Assert.Equal(Now, root.CreationTime);

        var child = await service.CreateAsync(new ChartOfAccountRequest
        {
            Code = "1100",
            Name = "Cash and Cash Equivalents",
            AccountType = AccountType.Asset,
            ParentAccountId = root.Id,
            IsActive = true
        });

        Assert.Equal(root.Id, child.ParentAccountId);
        Assert.Equal("1000", child.ParentAccountCode);
        Assert.Equal("Assets", child.ParentAccountName);
        Assert.Equal("Debit", child.NormalBalance);

        var revenue = await service.CreateAsync(new ChartOfAccountRequest
        {
            Code = "4000",
            Name = "Revenue",
            AccountType = AccountType.Revenue,
            IsActive = true
        });
        Assert.Equal("Revenue", revenue.AccountTypeLabel);
        Assert.Equal("Credit", revenue.NormalBalance);

        var rows = await service.GetAllAsync();
        Assert.Equal(3, rows.Count);
        var listedRoot = rows.Single(row => row.Id == root.Id);
        Assert.Equal(1, listedRoot.ChildCount);
        var listedChild = rows.Single(row => row.Id == child.Id);
        Assert.Equal("1000", listedChild.ParentAccountCode);
        Assert.Equal("Assets", listedChild.ParentAccountName);

        var loaded = await service.GetAsync(child.Id);
        Assert.NotNull(loaded);
        Assert.Equal("Cash and Cash Equivalents", loaded!.Name);
        Assert.Equal("1000", loaded.ParentAccountCode);
    }

    [Fact]
    public async Task Enforces_unique_codes_and_tenant_isolation()
    {
        await using var harness = new TestHarness();
        var acmeId = Guid.NewGuid();
        var globexId = Guid.NewGuid();
        var acmeUserId = Guid.NewGuid();
        var globexUserId = Guid.NewGuid();
        harness.AddTenant(acmeId, "acme");
        harness.AddTenant(globexId, "globex");

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeService = CreateService(harness, acmeId, acmeUserId);
        var acmeRoot = await acmeService.CreateAsync(new ChartOfAccountRequest
        {
            Code = "1000",
            Name = "Assets",
            AccountType = AccountType.Asset,
            IsActive = true
        });

        var duplicate = await Assert.ThrowsAsync<ValidationAppException>(() =>
            acmeService.CreateAsync(new ChartOfAccountRequest
            {
                Code = " 1000 ",
                Name = "Duplicate assets",
                AccountType = AccountType.Asset,
                IsActive = true
            }));
        Assert.Contains("already exists", string.Join(" ", duplicate.Errors));

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexService = CreateService(harness, globexId, globexUserId);

        var globexRoot = await globexService.CreateAsync(new ChartOfAccountRequest
        {
            Code = "1000",
            Name = "Globex Assets",
            AccountType = AccountType.Asset,
            IsActive = true
        });
        Assert.NotEqual(acmeRoot.Id, globexRoot.Id);
        Assert.Null(await globexService.GetAsync(acmeRoot.Id));
        Assert.Single(await globexService.GetAllAsync());

        var missingParent = await Assert.ThrowsAsync<ValidationAppException>(() =>
            globexService.CreateAsync(new ChartOfAccountRequest
            {
                Code = "1100",
                Name = "Foreign parent child",
                AccountType = AccountType.Asset,
                ParentAccountId = acmeRoot.Id,
                IsActive = true
            }));
        Assert.Contains("parent account", string.Join(" ", missingParent.Errors), StringComparison.OrdinalIgnoreCase);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            globexService.UpdateAsync(acmeRoot.Id, new ChartOfAccountRequest
            {
                Code = "1000",
                Name = "Tampered",
                AccountType = AccountType.Asset,
                IsActive = true
            }));
        await Assert.ThrowsAsync<NotFoundException>(() => globexService.DeleteAsync(acmeRoot.Id));
    }

    [Fact]
    public async Task Rejects_invalid_parents_cycles_type_changes_and_parent_deletes()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = CreateService(harness, tenantId, userId);

        var assetRoot = await service.CreateAsync(new ChartOfAccountRequest
        {
            Code = "1000",
            Name = "Assets",
            AccountType = AccountType.Asset,
            IsActive = true
        });
        var assetChild = await service.CreateAsync(new ChartOfAccountRequest
        {
            Code = "1100",
            Name = "Cash",
            AccountType = AccountType.Asset,
            ParentAccountId = assetRoot.Id,
            IsActive = true
        });
        var liabilityRoot = await service.CreateAsync(new ChartOfAccountRequest
        {
            Code = "2000",
            Name = "Liabilities",
            AccountType = AccountType.Liability,
            IsActive = true
        });

        var mismatchedType = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(new ChartOfAccountRequest
            {
                Code = "1200",
                Name = "Mismatched child",
                AccountType = AccountType.Asset,
                ParentAccountId = liabilityRoot.Id,
                IsActive = true
            }));
        Assert.Contains("same account type", string.Join(" ", mismatchedType.Errors));

        var selfParent = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.UpdateAsync(assetRoot.Id, new ChartOfAccountRequest
            {
                Code = "1000",
                Name = "Assets",
                AccountType = AccountType.Asset,
                ParentAccountId = assetRoot.Id,
                IsActive = true
            }));
        Assert.Contains("own parent", string.Join(" ", selfParent.Errors));

        var cycle = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.UpdateAsync(assetRoot.Id, new ChartOfAccountRequest
            {
                Code = "1000",
                Name = "Assets",
                AccountType = AccountType.Asset,
                ParentAccountId = assetChild.Id,
                IsActive = true
            }));
        Assert.Contains("descendants", string.Join(" ", cycle.Errors));

        var typeChange = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.UpdateAsync(assetRoot.Id, new ChartOfAccountRequest
            {
                Code = "1000",
                Name = "Assets",
                AccountType = AccountType.Liability,
                IsActive = true
            }));
        Assert.Contains("child accounts", string.Join(" ", typeChange.Errors));

        var blockedDelete = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.DeleteAsync(assetRoot.Id));
        Assert.Contains("child accounts", string.Join(" ", blockedDelete.Errors));

        await service.UpdateAsync(assetChild.Id, new ChartOfAccountRequest
        {
            Code = "1100",
            Name = "Cash and Bank",
            AccountType = AccountType.Asset,
            ParentAccountId = assetRoot.Id,
            Description = "Updated account",
            IsActive = false
        });
        var updated = await service.GetAsync(assetChild.Id);
        Assert.NotNull(updated);
        Assert.Equal("Cash and Bank", updated!.Name);
        Assert.Equal("Updated account", updated.Description);
        Assert.False(updated.IsActive);

        await service.DeleteAsync(assetChild.Id);
        await service.DeleteAsync(assetRoot.Id);
        Assert.Null(await service.GetAsync(assetChild.Id));
        Assert.Null(await service.GetAsync(assetRoot.Id));
        Assert.Single(await service.GetAllAsync());
    }

    [Fact]
    public void Validator_rejects_missing_fields_and_invalid_values()
    {
        var validator = new ChartOfAccountRequestValidator();

        var valid = validator.Validate(new ChartOfAccountRequest
        {
            Code = "1000",
            Name = "Assets",
            AccountType = AccountType.Asset,
            IsActive = true
        });
        Assert.True(valid.IsValid);

        var invalid = validator.Validate(new ChartOfAccountRequest
        {
            Code = new string('A', 33),
            Name = string.Empty,
            AccountType = (AccountType)999,
            ParentAccountId = Guid.Empty,
            Description = new string('D', 1001),
            IsActive = true
        });
        Assert.False(invalid.IsValid);
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(ChartOfAccountRequest.Code));
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(ChartOfAccountRequest.Name));
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(ChartOfAccountRequest.AccountType));
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(ChartOfAccountRequest.ParentAccountId));
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(ChartOfAccountRequest.Description));
    }

    private static ChartOfAccountsService CreateService(TestHarness harness, Guid tenantId, Guid userId) =>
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
