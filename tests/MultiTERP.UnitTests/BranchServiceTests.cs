using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class BranchServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Branch_crud_normalizes_codes_and_keeps_a_single_head_office()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new BranchService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(Now));

        var hq = await service.CreateAsync(new BranchRequest
        {
            Name = "Head Office",
            Code = " hq ",
            City = "Springfield",
            IsHeadOffice = true,
            IsActive = true
        });

        Assert.Equal("HQ", hq.Code);
        Assert.True(hq.IsHeadOffice);
        Assert.Equal(Now, hq.CreationTime);

        var branch = await service.CreateAsync(new BranchRequest
        {
            Name = "West Branch",
            Code = "west-01",
            City = "Denver",
            IsHeadOffice = true,
            IsActive = true
        });

        Assert.Equal("WEST-01", branch.Code);
        Assert.True(branch.IsHeadOffice);

        var all = await service.GetAllAsync();
        Assert.Equal(2, all.Count);
        Assert.Equal("WEST-01", all[0].Code);
        Assert.False(all.Single(item => item.Code == "HQ").IsHeadOffice);

        var duplicate = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(new BranchRequest { Name = "Duplicate", Code = "WEST-01" }));
        Assert.Contains("already exists", string.Join(" ", duplicate.Errors));

        await service.UpdateAsync(branch.Id, new BranchRequest
        {
            Name = "West Coast Branch",
            Code = "WEST-01",
            City = "Seattle",
            IsHeadOffice = true,
            IsActive = false
        });

        var updated = await service.GetAsync(branch.Id);
        Assert.NotNull(updated);
        Assert.Equal("West Coast Branch", updated!.Name);
        Assert.Equal("Seattle", updated.City);
        Assert.False(updated.IsActive);

        await service.DeleteAsync(branch.Id);
        Assert.Null(await service.GetAsync(branch.Id));
        Assert.Single(await service.GetAllAsync());
    }

    [Fact]
    public async Task Branch_codes_are_unique_per_tenant()
    {
        await using var harness = new TestHarness();
        var acmeId = Guid.NewGuid();
        var globexId = Guid.NewGuid();
        harness.AddTenant(acmeId, "acme");
        harness.AddTenant(globexId, "globex");

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeService = new BranchService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), acmeId),
            new FixedClock(Now));
        await acmeService.CreateAsync(new BranchRequest { Name = "Acme HQ", Code = "HQ", IsActive = true });

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexService = new BranchService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), globexId),
            new FixedClock(Now));
        var globexBranch = await globexService.CreateAsync(new BranchRequest
        {
            Name = "Globex HQ",
            Code = "HQ",
            IsActive = true
        });

        Assert.Equal("HQ", globexBranch.Code);
        Assert.Single(await globexService.GetAllAsync());
        Assert.DoesNotContain("Acme HQ", (await globexService.GetAllAsync()).Select(x => x.Name));
    }

    private sealed class FakeCurrentUser(Guid? userId, Guid? tenantId) : ICurrentUserService
    {
        public Guid? UserId { get; } = userId;
        public string? UserName => "admin@example.test";
        public string? DisplayName => "Test Admin";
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
