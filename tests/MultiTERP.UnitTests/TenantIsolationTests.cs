using Microsoft.EntityFrameworkCore;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Domain.CRM.Entities;
using MultiTERP.Infrastructure.Persistence;
using MultiTERP.Application.Common.Security;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class TenantIsolationTests
{
    [Fact]
    public async Task Query_filter_switches_with_ambient_tenant()
    {
        await using var harness = new TestHarness();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        harness.AddTenant(tenantA, "alpha");
        harness.AddTenant(tenantB, "beta");
        harness.Db.CustomerTypes.AddRange(
            new CustomerTypes { TenantId = tenantA, Name = "Alpha Customer Type" },
            new CustomerTypes { TenantId = tenantB, Name = "Beta Customer Type" });
        harness.Db.LeadSources.AddRange(
            new LeadSources { TenantId = tenantA, Name = "Alpha Lead Source" },
            new LeadSources { TenantId = tenantB, Name = "Beta Lead Source" });
        harness.Db.LeadStages.AddRange(
            new LeadStages { TenantId = tenantA, Name = "Alpha Stage" },
            new LeadStages { TenantId = tenantB, Name = "Beta Stage" });
        harness.Db.SalesPipelines.AddRange(
            new SalesPipelines { TenantId = tenantA, Name = "Alpha Sales Pipeline" },
            new SalesPipelines { TenantId = tenantB, Name = "Beta Sales Pipeline" });
        harness.Db.Services.AddRange(
            new CrmServices { TenantId = tenantA, Name = "Alpha Service" },
            new CrmServices { TenantId = tenantB, Name = "Beta Service" });
        harness.Db.CrmLeads.AddRange(
            new CrmLeads
            {
                TenantId = tenantA,
                Name = "Alpha Lead",
                CustomerTypeId = Guid.NewGuid(),
                LeadSourceId = Guid.NewGuid(),
                LeadStageId = Guid.NewGuid(),
                ServiceId = Guid.NewGuid()
            },
            new CrmLeads
            {
                TenantId = tenantB,
                Name = "Beta Lead",
                CustomerTypeId = Guid.NewGuid(),
                LeadSourceId = Guid.NewGuid(),
                LeadStageId = Guid.NewGuid(),
                ServiceId = Guid.NewGuid()
            });
        harness.Db.LeadStageHistories.AddRange(
            new LeadStageHistories
            {
                TenantId = tenantA,
                LeadId = Guid.NewGuid(),
                NewStageId = Guid.NewGuid()
            },
            new LeadStageHistories
            {
                TenantId = tenantB,
                LeadId = Guid.NewGuid(),
                NewStageId = Guid.NewGuid()
            });

        await harness.Db.SaveChangesAsync();

        harness.TenantContext.SetTenant(tenantA, "alpha");
        var visibleToA = await harness.Db.CustomerTypes.AsNoTracking().ToListAsync();
        Assert.Single(visibleToA);
        Assert.Equal("Alpha Customer Type", visibleToA[0].Name);
        Assert.Single(await harness.Db.LeadSources.AsNoTracking().ToListAsync());
        Assert.Single(await harness.Db.LeadStages.AsNoTracking().ToListAsync());
        Assert.Single(await harness.Db.SalesPipelines.AsNoTracking().ToListAsync());
        Assert.Single(await harness.Db.Services.AsNoTracking().ToListAsync());
        Assert.Single(await harness.Db.CrmLeads.AsNoTracking().ToListAsync());
        Assert.Single(await harness.Db.LeadStageHistories.AsNoTracking().ToListAsync());

        harness.TenantContext.SetTenant(tenantB, "beta");
        var visibleToB = await harness.Db.CustomerTypes.AsNoTracking().ToListAsync();
        Assert.Single(visibleToB);
        Assert.Equal("Beta Customer Type", visibleToB[0].Name);
        Assert.Single(await harness.Db.LeadSources.AsNoTracking().ToListAsync());
        Assert.Single(await harness.Db.LeadStages.AsNoTracking().ToListAsync());
        Assert.Single(await harness.Db.SalesPipelines.AsNoTracking().ToListAsync());
        Assert.Single(await harness.Db.Services.AsNoTracking().ToListAsync());
        Assert.Single(await harness.Db.CrmLeads.AsNoTracking().ToListAsync());
        Assert.Single(await harness.Db.LeadStageHistories.AsNoTracking().ToListAsync());

        harness.TenantContext.SetHost();
        var visibleToHost = await harness.Db.CustomerTypes.AsNoTracking().ToListAsync();
        Assert.Equal(2, visibleToHost.Count);
        Assert.Equal(2, (await harness.Db.LeadSources.AsNoTracking().ToListAsync()).Count);
        Assert.Equal(2, (await harness.Db.LeadStages.AsNoTracking().ToListAsync()).Count);
        Assert.Equal(2, (await harness.Db.SalesPipelines.AsNoTracking().ToListAsync()).Count);
        Assert.Equal(2, (await harness.Db.Services.AsNoTracking().ToListAsync()).Count);
        Assert.Equal(2, (await harness.Db.CrmLeads.AsNoTracking().ToListAsync()).Count);
        Assert.Equal(2, (await harness.Db.LeadStageHistories.AsNoTracking().ToListAsync()).Count);

        harness.TenantContext.Clear();
        var anonymous = await harness.Db.CustomerTypes.AsNoTracking().ToListAsync();
        Assert.Empty(anonymous);
        Assert.Empty(await harness.Db.LeadSources.AsNoTracking().ToListAsync());
        Assert.Empty(await harness.Db.LeadStages.AsNoTracking().ToListAsync());
        Assert.Empty(await harness.Db.SalesPipelines.AsNoTracking().ToListAsync());
        Assert.Empty(await harness.Db.Services.AsNoTracking().ToListAsync());
        Assert.Empty(await harness.Db.CrmLeads.AsNoTracking().ToListAsync());
        Assert.Empty(await harness.Db.LeadStageHistories.AsNoTracking().ToListAsync());
    }
}

public sealed class TestHarness : IAsyncDisposable
{
    public TenantContext TenantContext { get; } = new();
    public ApplicationDbContext Db { get; }

    public TestHarness()
    {
        TenantContext.SetHost();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"multiterp-tests-{Guid.NewGuid():N}")
            .Options;

        Db = new ApplicationDbContext(options, TenantContext);
    }

    public void AddTenant(Guid tenantId, string slug)
    {
        Db.Tenants.Add(new Tenant
        {
            Id = tenantId,
            Name = slug,
            Slug = slug,
            IsActive = true
        });
    }

    public void AddUser(Guid userId, Guid? tenantId, bool isHost)
    {
        Db.Users.Add(new AppUser
        {
            Id = userId,
            TenantId = tenantId,
            Email = $"{userId:N}@example.test",
            NormalizedEmail = $"{userId:N}@example.test",
            DisplayName = "Test User",
            PasswordHash = "not-used",
            IsHost = isHost,
            IsActive = true
        });
    }

    public void EnablePage(Guid tenantId, string moduleKey, string pageKey, bool enabled)
    {
        Db.TenantModules.Add(new TenantModule
        {
            TenantId = tenantId,
            ModuleKey = moduleKey,
            IsEnabled = true
        });

        Db.TenantPages.Add(new TenantPage
        {
            TenantId = tenantId,
            ModuleKey = moduleKey,
            PageKey = pageKey,
            IsEnabled = enabled
        });
    }

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
    }
}
