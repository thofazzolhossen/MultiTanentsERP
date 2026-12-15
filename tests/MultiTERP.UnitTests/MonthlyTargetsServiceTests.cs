using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Domain.CRM.Entities;
using MultiTERP.Infrastructure.Persistence;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class MonthlyTargetsServiceTests
{
    [Fact]
    public async Task Summary_aggregates_owner_targets_and_measures_won_deals()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var aliceId = Guid.NewGuid();
        var bobId = Guid.NewGuid();
        var now = new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc);
        var previousMonth = now.AddMonths(-1);

        harness.AddTenant(tenantId, "acme");
        harness.AddUser(aliceId, tenantId, isHost: false);
        harness.AddUser(bobId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");

        var alice = await harness.Db.Users.FindAsync(aliceId);
        alice!.DisplayName = "Alice Seller";
        var bob = await harness.Db.Users.FindAsync(bobId);
        bob!.DisplayName = "Bob Seller";

        harness.Db.MonthlyTargets.AddRange(
            new MonthlyTargets
            {
                TenantId = tenantId,
                Year = now.Year,
                Month = now.Month,
                AssignedUserId = aliceId,
                TargetAmount = 20000m,
                Notes = "December push"
            },
            new MonthlyTargets
            {
                TenantId = tenantId,
                Year = now.Year,
                Month = now.Month,
                AssignedUserId = bobId,
                TargetAmount = 10000m
            },
            new MonthlyTargets
            {
                TenantId = tenantId,
                Year = previousMonth.Year,
                Month = previousMonth.Month,
                AssignedUserId = aliceId,
                TargetAmount = 12000m
            });

        harness.Db.CrmLeads.AddRange(
            WonLead(tenantId, aliceId, 10000m, now.AddDays(-10)),
            WonLead(tenantId, aliceId, 5000m, now.AddDays(-5)),
            WonLead(tenantId, bobId, 10000m, now.AddDays(-3)),
            WonLead(tenantId, aliceId, 3000m, previousMonth.AddDays(-4)),
            new CrmLeads
            {
                TenantId = tenantId,
                Name = "Still open",
                CompanyName = "Contoso",
                EstimatedBudget = 9999m,
                AssignedUserId = aliceId,
                CustomerTypeId = Guid.NewGuid(),
                LeadSourceId = Guid.NewGuid(),
                LeadStageId = Guid.NewGuid(),
                ServiceId = Guid.NewGuid(),
                CreationTime = now
            });

        await harness.Db.SaveChangesAsync();

        var service = new MonthlyTargetsService(
            harness.Db,
            new FakeCurrentUser(aliceId, tenantId),
            new FixedClock(now));

        var summary = await service.GetSummaryAsync();

        Assert.Equal(30000m, summary.TargetAmount);
        Assert.Equal(25000m, summary.AchievedAmount);
        Assert.Equal(83.3m, summary.AttainmentPercent);
        Assert.Equal(5000m, summary.RemainingAmount);
        Assert.Equal(3, summary.WonDeals);
        Assert.Equal(2, summary.TargetCount);
        Assert.Equal(31, summary.DaysInMonth);
        Assert.Equal(15, summary.DaysElapsed);
        Assert.Equal(16, summary.DaysLeft);
        Assert.Equal(48.4m, summary.ExpectedPacePercent);
        Assert.Equal("On track", summary.Status);
        Assert.Contains("$5,000 left", summary.Insight);
        Assert.Contains("2 target owners", summary.Insight);
        Assert.Equal(12000m, summary.PreviousMonthTarget);
        Assert.Equal(3000m, summary.PreviousMonthAchieved);
        Assert.Equal(25m, summary.PreviousMonthAttainmentPercent);

        var rows = await service.GetAllAsync();

        Assert.Equal(3, rows.Count);
        Assert.Equal("December 2026", rows[0].MonthLabel);
        Assert.Equal("Alice Seller", rows[0].OwnerName);
        Assert.Equal(15000m, rows[0].AchievedAmount);
        Assert.Equal("On track", rows[0].Status);
        Assert.Equal("Bob Seller", rows[1].OwnerName);
        Assert.Equal(10000m, rows[1].AchievedAmount);
        Assert.Equal("November 2026", rows[2].MonthLabel);
        Assert.Equal("Missed", rows[2].Status);
        Assert.Equal(25m, rows[2].AttainmentPercent);

        var page = await service.GetPageAsync();

        Assert.Equal(2, page.Owners.Count);
        Assert.Equal(aliceId, page.DefaultOwnerId);
        Assert.Equal(summary.TargetAmount, page.Summary.TargetAmount);
    }

    [Fact]
    public async Task Monthly_target_crud_keeps_one_live_target_per_owner_and_month()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var aliceId = Guid.NewGuid();
        var bobId = Guid.NewGuid();
        var now = new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc);

        harness.AddTenant(tenantId, "acme");
        harness.AddUser(aliceId, tenantId, isHost: false);
        harness.AddUser(bobId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "acme");

        var bob = await harness.Db.Users.FindAsync(bobId);
        bob!.DisplayName = "Bob Seller";

        var service = new MonthlyTargetsService(
            harness.Db,
            new FakeCurrentUser(aliceId, tenantId),
            new FixedClock(now));

        var created = await service.CreateAsync(new MonthlyTargetRequest
        {
            Year = 2027,
            Month = 1,
            AssignedUserId = aliceId,
            TargetAmount = 10000m,
            Notes = "New year goal"
        });

        Assert.Equal("January 2027", created.MonthLabel);
        Assert.Equal(aliceId, created.AssignedUserId);
        Assert.Equal(10000m, created.TargetAmount);
        Assert.True(await service.TargetExistsAsync(2027, 1, aliceId));
        Assert.False(await service.TargetExistsAsync(2027, 1, aliceId, created.Id));
        Assert.False(await service.TargetExistsAsync(2027, 1, bobId));
        Assert.True(await service.OwnerExistsAsync(aliceId));
        Assert.False(await service.OwnerExistsAsync(Guid.NewGuid()));

        await service.UpdateAsync(created.Id, new MonthlyTargetRequest
        {
            Year = 2027,
            Month = 2,
            AssignedUserId = bobId,
            TargetAmount = 12500m,
            Notes = "Revised goal"
        });

        var updated = await service.GetAsync(created.Id);

        Assert.NotNull(updated);
        Assert.Equal("February 2027", updated!.MonthLabel);
        Assert.Equal(bobId, updated.AssignedUserId);
        Assert.Equal("Bob Seller", updated.OwnerName);
        Assert.Equal(12500m, updated.TargetAmount);
        Assert.Equal("Revised goal", updated.Notes);

        await service.DeleteAsync(created.Id);

        Assert.Null(await service.GetAsync(created.Id));
        Assert.False(await service.TargetExistsAsync(2027, 2, bobId));
    }

    private static CrmLeads WonLead(Guid tenantId, Guid ownerId, decimal value, DateTime convertedAt) => new()
    {
        TenantId = tenantId,
        Name = "Won lead " + convertedAt.ToString("yyyyMMdd"),
        CompanyName = "Northwind",
        EstimatedBudget = value,
        AssignedUserId = ownerId,
        CustomerTypeId = Guid.NewGuid(),
        LeadSourceId = Guid.NewGuid(),
        LeadStageId = Guid.NewGuid(),
        ServiceId = Guid.NewGuid(),
        IsConvertedToDeal = true,
        ConvertedToDealTime = convertedAt,
        CreationTime = convertedAt.AddDays(-20)
    };

    private sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }

    private sealed class FakeCurrentUser(Guid? userId, Guid? tenantId) : ICurrentUserService
    {
        public Guid? UserId { get; } = userId;
        public string? UserName => "test@example.test";
        public string? DisplayName => "Test User";
        public Guid? TenantId { get; } = tenantId;
        public string? TenantSlug => "acme";
        public bool IsHost => false;
        public bool IsAuthenticated => true;
    }
}
