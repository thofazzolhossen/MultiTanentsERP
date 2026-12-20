using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Domain.CRM.Entities;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class CrmDashboardServiceTests
{
    [Fact]
    public async Task Dashboard_composes_pipeline_follow_up_and_momentum_figures()
    {
        await using var harness = new TestHarness();
        var now = new DateTime(2026, 12, 15, 9, 30, 0, DateTimeKind.Utc);
        var today = now.Date;
        var tenantId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();

        harness.AddTenant(tenantId, "crm-dashboard");
        harness.AddUser(ownerId, tenantId, isHost: false);

        var newStage = new LeadStages
        {
            TenantId = tenantId,
            Name = "New",
            CreationTime = now.AddMonths(-6),
            CreatorId = ownerId
        };

        var qualifiedStage = new LeadStages
        {
            TenantId = tenantId,
            Name = "Qualified",
            CreationTime = now.AddMonths(-5),
            CreatorId = ownerId
        };

        var wonStage = new LeadStages
        {
            TenantId = tenantId,
            Name = "Won",
            CreationTime = now.AddMonths(-4),
            CreatorId = ownerId
        };

        var source = new LeadSources
        {
            TenantId = tenantId,
            Name = "Website",
            CreationTime = now.AddMonths(-6),
            CreatorId = ownerId
        };

        harness.Db.LeadStages.AddRange(newStage, qualifiedStage, wonStage);
        harness.Db.LeadSources.Add(source);

        harness.Db.CrmLeads.AddRange(
            new CrmLeads
            {
                TenantId = tenantId,
                Name = "Overdue opportunity",
                CompanyName = "Contoso",
                EstimatedBudget = 1000m,
                ExpectedCloseDate = today.AddDays(10),
                NextFollowUpDate = today.AddDays(-3),
                CustomerTypeId = Guid.NewGuid(),
                LeadSourceId = source.Id,
                LeadStageId = qualifiedStage.Id,
                ServiceId = Guid.NewGuid(),
                AssignedUserId = ownerId,
                CreationTime = now.AddDays(-10),
                CreatorId = ownerId
            },
            new CrmLeads
            {
                TenantId = tenantId,
                Name = "Due today opportunity",
                CompanyName = "Fabrikam",
                EstimatedBudget = 5000m,
                ExpectedCloseDate = today.AddDays(20),
                NextFollowUpDate = today,
                CustomerTypeId = Guid.NewGuid(),
                LeadSourceId = source.Id,
                LeadStageId = newStage.Id,
                ServiceId = Guid.NewGuid(),
                AssignedUserId = ownerId,
                CreationTime = now.AddDays(-2),
                CreatorId = ownerId
            },
            new CrmLeads
            {
                TenantId = tenantId,
                Name = "Won deal",
                CompanyName = "Northwind",
                EstimatedBudget = 2000m,
                CustomerTypeId = Guid.NewGuid(),
                LeadSourceId = source.Id,
                LeadStageId = wonStage.Id,
                ServiceId = Guid.NewGuid(),
                AssignedUserId = ownerId,
                IsConvertedToDeal = true,
                ConvertedToDealTime = now.AddDays(-1),
                CreationTime = now.AddDays(-30),
                CreatorId = ownerId
            });

        await harness.Db.SaveChangesAsync();

        var service = new CrmDashboardService(harness.Db, new FixedClock(now));
        var dashboard = await service.GetAsync();

        Assert.Equal(3, dashboard.Kpis.TotalLeads);
        Assert.Equal(2, dashboard.Kpis.ActiveLeads);
        Assert.Equal(1, dashboard.Kpis.ConvertedLeads);
        Assert.Equal(33.3m, Math.Round(dashboard.Kpis.ConversionRate, 1));
        Assert.Equal(6000m, dashboard.Kpis.PipelineValue);
        Assert.Equal(2000m, dashboard.Kpis.WonValue);
        Assert.Equal(1, dashboard.Kpis.OverdueFollowUps);
        Assert.Equal(1, dashboard.Kpis.DueTodayFollowUps);
        Assert.Equal(1000m, dashboard.Kpis.OverdueValue);
        Assert.Equal(3, dashboard.Kpis.OldestOverdueDays);

        Assert.Equal(3, dashboard.Funnel.Count);
        Assert.Equal(10, dashboard.Funnel[0].StageWeight);
        Assert.Equal(90, dashboard.Funnel[^1].StageWeight);
        Assert.Equal(2, dashboard.Funnel.Sum(x => x.LeadCount));

        var opportunityNames = dashboard.Opportunities.Select(x => x.Name).ToList();
        Assert.Equal(["Due today opportunity", "Overdue opportunity"], opportunityNames);

        Assert.Collection(
            dashboard.Attention,
            row =>
            {
                Assert.Equal("Overdue opportunity", row.Name);
                Assert.Equal("overdue", row.Severity);
                Assert.Equal(3, row.DaysOverdue);
            },
            row =>
            {
                Assert.Equal("Due today opportunity", row.Name);
                Assert.Equal("today", row.Severity);
                Assert.Equal(0, row.DaysOverdue);
            });

        var insight = Assert.Single(dashboard.Insights, x => x.Title == "Recover overdue follow-ups");
        Assert.Equal("critical", insight.Tone);
        Assert.Contains("$1,000", insight.Message);

        var owner = Assert.Single(dashboard.Owners);
        Assert.Equal("Test User", owner.Name);
        Assert.Equal(6000m, owner.PipelineValue);
        Assert.Equal(2, owner.ActiveLeads);
        Assert.Equal(1, owner.OverdueFollowUps);
    }

    [Fact]
    public async Task Sales_executive_dashboard_is_scoped_to_the_assigned_owner()
    {
        await using var harness = new TestHarness();
        var now = new DateTime(2026, 12, 15, 9, 30, 0, DateTimeKind.Utc);
        var today = now.Date;
        var tenantId = Guid.NewGuid();
        var aliceId = Guid.NewGuid();
        var bobId = Guid.NewGuid();

        harness.AddTenant(tenantId, "crm-sales-view");
        harness.AddUser(aliceId, tenantId, isHost: false);
        harness.AddUser(bobId, tenantId, isHost: false);
        harness.TenantContext.SetTenant(tenantId, "crm-sales-view");

        var alice = await harness.Db.Users.FindAsync(aliceId);
        alice!.DisplayName = "Alice Seller";
        var bob = await harness.Db.Users.FindAsync(bobId);
        bob!.DisplayName = "Bob Seller";

        var newStage = new LeadStages
        {
            TenantId = tenantId,
            Name = "New",
            CreationTime = now.AddMonths(-2),
            CreatorId = aliceId
        };
        var wonStage = new LeadStages
        {
            TenantId = tenantId,
            Name = "Won",
            CreationTime = now.AddMonths(-1),
            CreatorId = aliceId
        };
        var source = new LeadSources
        {
            TenantId = tenantId,
            Name = "Website",
            CreationTime = now.AddMonths(-2),
            CreatorId = aliceId
        };

        harness.Db.LeadStages.AddRange(newStage, wonStage);
        harness.Db.LeadSources.Add(source);

        var aliceOpen = Lead(tenantId, aliceId, "Alice open", 4000m, newStage.Id, source.Id, now.AddDays(-5));
        aliceOpen.NextFollowUpDate = today.AddDays(-2);
        aliceOpen.ExpectedCloseDate = today.AddDays(20);

        var aliceWon = Lead(tenantId, aliceId, "Alice won", 3000m, wonStage.Id, source.Id, now.AddDays(-20));
        aliceWon.IsConvertedToDeal = true;
        aliceWon.ConvertedToDealTime = now.AddDays(-1);

        var bobOpen = Lead(tenantId, bobId, "Bob open", 9000m, newStage.Id, source.Id, now.AddDays(-4));
        bobOpen.NextFollowUpDate = today.AddDays(-1);

        var bobWon = Lead(tenantId, bobId, "Bob won", 2000m, wonStage.Id, source.Id, now.AddDays(-15));
        bobWon.IsConvertedToDeal = true;
        bobWon.ConvertedToDealTime = now.AddDays(-2);

        var unassigned = Lead(tenantId, null, "Unassigned open", 7000m, newStage.Id, source.Id, now.AddDays(-3));
        unassigned.NextFollowUpDate = today;

        harness.Db.CrmLeads.AddRange(aliceOpen, aliceWon, bobOpen, bobWon, unassigned);
        harness.Db.MonthlyTargets.AddRange(
            new MonthlyTargets
            {
                TenantId = tenantId,
                Year = now.Year,
                Month = now.Month,
                AssignedUserId = aliceId,
                TargetAmount = 5000m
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
                Year = now.AddMonths(-1).Year,
                Month = now.AddMonths(-1).Month,
                AssignedUserId = aliceId,
                TargetAmount = 2500m
            });
        harness.Db.LeadStageHistories.AddRange(
            new LeadStageHistories
            {
                TenantId = tenantId,
                LeadId = aliceOpen.Id,
                NewStageId = newStage.Id,
                Remarks = "Alice moved",
                CreationTime = now.AddHours(-2)
            },
            new LeadStageHistories
            {
                TenantId = tenantId,
                LeadId = bobOpen.Id,
                NewStageId = newStage.Id,
                Remarks = "Bob moved",
                CreationTime = now.AddHours(-1)
            },
            new LeadStageHistories
            {
                TenantId = tenantId,
                LeadId = unassigned.Id,
                NewStageId = newStage.Id,
                Remarks = "Unassigned moved",
                CreationTime = now.AddMinutes(-30)
            });

        await harness.Db.SaveChangesAsync();

        var service = new CrmDashboardService(harness.Db, new FixedClock(now));
        var dashboard = await service.GetSalesExecutiveAsync(aliceId);

        Assert.Equal(2, dashboard.Kpis.TotalLeads);
        Assert.Equal(1, dashboard.Kpis.ActiveLeads);
        Assert.Equal(1, dashboard.Kpis.ConvertedLeads);
        Assert.Equal(4000m, dashboard.Kpis.PipelineValue);
        Assert.Equal(3000m, dashboard.Kpis.WonValue);
        Assert.Equal(3000m, dashboard.Kpis.WonValueThisMonth);
        Assert.Equal(1, dashboard.Kpis.WonDealsThisMonth);
        Assert.Equal(1, dashboard.Kpis.OverdueFollowUps);
        Assert.Equal(0, dashboard.Kpis.UnassignedActiveLeads);
        Assert.Empty(dashboard.Owners);

        var opportunity = Assert.Single(dashboard.Opportunities);
        Assert.Equal("Alice open", opportunity.Name);
        Assert.Equal("Alice Seller", opportunity.OwnerName);
        var attention = Assert.Single(dashboard.Attention);
        Assert.Equal("Alice open", attention.Name);

        var activity = Assert.Single(dashboard.Activity);
        Assert.Equal("Alice moved", activity.Remarks);
        Assert.Equal("Alice open", activity.LeadName);

        var sourceRow = Assert.Single(dashboard.Sources);
        Assert.Equal("Website", sourceRow.Name);
        Assert.Equal(2, sourceRow.Leads);
        Assert.Equal(1, sourceRow.WonDeals);
        Assert.Equal(4000m, sourceRow.PipelineValue);
        Assert.Equal(3000m, sourceRow.WonValue);
        Assert.Equal(50m, sourceRow.ConversionRate);

        var stage = Assert.Single(dashboard.Funnel, x => x.LeadCount > 0);
        Assert.Equal(newStage.Id, stage.StageId);
        Assert.Equal(1, stage.LeadCount);

        Assert.Equal("December 2026", dashboard.Target.MonthLabel);
        Assert.Equal(5000m, dashboard.Target.TargetAmount);
        Assert.Equal(3000m, dashboard.Target.AchievedAmount);
        Assert.Equal(60m, dashboard.Target.AttainmentPercent);
        Assert.Equal(2000m, dashboard.Target.RemainingAmount);
        Assert.Equal(1, dashboard.Target.TargetCount);
        Assert.Equal(16, dashboard.Target.DaysLeft);
        Assert.Equal("On track", dashboard.Target.Status);
        Assert.Equal("info", dashboard.Target.StatusTone);

        var admin = await service.GetAsync();
        Assert.Equal(5, admin.Kpis.TotalLeads);
        Assert.Equal(15000m, admin.Target.TargetAmount);
        Assert.Equal(5000m, admin.Target.AchievedAmount);
        Assert.Equal(2, admin.Target.TargetCount);
        Assert.Equal(3, admin.Activity.Count);
        Assert.NotEmpty(admin.Owners);
    }

    [Fact]
    public async Task Empty_tenant_gets_a_helpful_zero_state_dashboard()
    {
        await using var harness = new TestHarness();
        var now = new DateTime(2026, 12, 15, 9, 30, 0, DateTimeKind.Utc);

        var service = new CrmDashboardService(harness.Db, new FixedClock(now));
        var dashboard = await service.GetAsync();

        Assert.Equal(0, dashboard.Kpis.TotalLeads);
        Assert.Empty(dashboard.Funnel);
        Assert.Empty(dashboard.Opportunities);
        Assert.Empty(dashboard.Attention);
        Assert.Empty(dashboard.Activity);
        Assert.Contains(dashboard.Insights, x => x.Title == "Start the notebook");
    }

    private static CrmLeads Lead(
        Guid tenantId,
        Guid? assignedUserId,
        string name,
        decimal budget,
        Guid stageId,
        Guid sourceId,
        DateTime creationTime) =>
        new()
        {
            TenantId = tenantId,
            Name = name,
            CompanyName = name + " Co",
            EstimatedBudget = budget,
            CustomerTypeId = Guid.NewGuid(),
            LeadSourceId = sourceId,
            LeadStageId = stageId,
            ServiceId = Guid.NewGuid(),
            AssignedUserId = assignedUserId,
            CreationTime = creationTime,
            CreatorId = assignedUserId ?? tenantId
        };

    private sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }
}
