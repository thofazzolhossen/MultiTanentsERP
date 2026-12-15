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

    private sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }
}
