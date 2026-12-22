using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;

namespace MultiTERP.Application.CRM;

/// <summary>
/// Builds the CRM command-centre dashboard from the tenant's live pipeline.
/// All figures are computed on read so the dashboard is always consistent with
/// the lead, deal and stage-history data it links to.
/// </summary>
public sealed class CrmDashboardService : ICrmDashboardService
{
    private const int TrendMonths = 6;
    private const int TopSources = 5;
    private const int TopOwners = 5;
    private const int MaxOpportunities = 6;
    private const int MaxAttentionRows = 6;
    private const int MaxActivityRows = 8;
    private const int MaxInsights = 6;

    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly ITenantContext? _tenantContext;
    private readonly CrmDashboardCache? _cache;

    public CrmDashboardService(
        IApplicationDbContext db,
        IDateTimeProvider clock,
        ITenantContext? tenantContext = null,
        CrmDashboardCache? cache = null)
    {
        _db = db;
        _clock = clock;
        _tenantContext = tenantContext;
        _cache = cache;
    }

    public Task<CrmDashboardDto> GetAsync(CancellationToken cancellationToken = default) =>
        BuildAsync(null, cancellationToken);

    public Task<CrmDashboardDto> GetSalesExecutiveAsync(Guid userId, CancellationToken cancellationToken = default) =>
        BuildAsync(userId, cancellationToken);

    private async Task<CrmDashboardDto> BuildAsync(Guid? ownerId, CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext?.TenantId;
        if (_cache is not null && _cache.TryGet(tenantId, ownerId, out var cached) && cached is not null)
        {
            return cached;
        }

        var now = _clock.UtcNow;
        var today = now.Date;

        // One projected query keeps the snapshot O(n) over only the leads in scope:
        // every lead for administrators, assigned leads for a sales executive.
        var leadQuery = _db.CrmLeads.AsNoTracking();
        if (ownerId is Guid ownerUserId)
        {
            leadQuery = leadQuery.Where(x => x.AssignedUserId == ownerUserId);
        }

        var leadRows = await leadQuery
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.CompanyName,
                x.EstimatedBudget,
                x.ExpectedCloseDate,
                x.NextFollowUpDate,
                x.LeadStageId,
                x.LeadSourceId,
                x.AssignedUserId,
                x.IsConvertedToDeal,
                x.ConvertedToDealTime,
                x.CreationTime
            })
            .ToListAsync(cancellationToken);

        var leads = leadRows
            .Select(x => new LeadSnapshot(
                x.Id,
                x.Name,
                x.CompanyName,
                x.EstimatedBudget,
                x.ExpectedCloseDate,
                x.NextFollowUpDate,
                x.LeadStageId,
                x.LeadSourceId,
                x.AssignedUserId,
                x.IsConvertedToDeal,
                x.ConvertedToDealTime,
                x.CreationTime))
            .ToList();

        var stageRows = await _db.LeadStages
            .AsNoTracking()
            .OrderBy(x => x.CreationTime)
            .ThenBy(x => x.Name)
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(cancellationToken);

        var stages = stageRows
            .Select(x => new StageSnapshot(x.Id, x.Name))
            .ToList();

        var stageNames = stages.ToDictionary(x => x.Id, x => x.Name);

        var sourceIds = leads.Select(x => x.LeadSourceId).Distinct().ToList();
        var sourceNames = sourceIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.LeadSources
                .AsNoTracking()
                .Where(x => sourceIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var ownerIds = leads
            .Where(x => x.AssignedUserId is not null)
            .Select(x => x.AssignedUserId!.Value)
            .Distinct()
            .ToList();

        var userNames = ownerIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.Users
                .AsNoTracking()
                .Where(x => !x.IsHost && ownerIds.Contains(x.Id))
                .ToDictionaryAsync(
                    x => x.Id,
                    x => string.IsNullOrWhiteSpace(x.DisplayName) ? x.Email : x.DisplayName,
                    cancellationToken);

        var active = leads.Where(x => !x.IsConvertedToDeal).ToList();
        var converted = leads.Where(x => x.IsConvertedToDeal).ToList();

        var pipelineValue = active.Sum(x => x.EstimatedBudget);
        var wonValue = converted.Sum(x => x.EstimatedBudget);
        var conversionRate = Percent(converted.Count, leads.Count);
        var averageDealSize = converted.Count == 0 ? 0m : wonValue / converted.Count;
        var averageOpenValue = active.Count == 0 ? 0m : pipelineValue / active.Count;

        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var nextMonthStart = monthStart.AddMonths(1);
        var previousMonthStart = monthStart.AddMonths(-1);

        var newLeadsThisMonth = leads.Count(x => x.CreationTime >= monthStart && x.CreationTime < nextMonthStart);
        var newLeadsLastMonth = leads.Count(x => x.CreationTime >= previousMonthStart && x.CreationTime < monthStart);

        var wonThisMonth = converted
            .Where(x => x.ConvertedToDealTime is DateTime time && time >= monthStart && time < nextMonthStart)
            .ToList();

        var wonLastMonth = converted
            .Where(x => x.ConvertedToDealTime is DateTime time && time >= previousMonthStart && time < monthStart)
            .ToList();

        var wonValueThisMonth = wonThisMonth.Sum(x => x.EstimatedBudget);
        var wonValueLastMonth = wonLastMonth.Sum(x => x.EstimatedBudget);

        var conversionDays = converted
            .Where(x => x.ConvertedToDealTime is not null)
            .Select(x => Math.Max(0, (int)(x.ConvertedToDealTime!.Value - x.CreationTime).TotalDays))
            .ToList();

        var overdue = active
            .Where(x => x.NextFollowUpDate is DateTime date && date.Date < today)
            .ToList();

        var overdueValue = overdue.Sum(x => x.EstimatedBudget);
        var oldestOverdueDays = overdue
            .Select(x => (int)(today - x.NextFollowUpDate!.Value.Date).TotalDays)
            .DefaultIfEmpty(0)
            .Max();

        var dueTodayCount = active.Count(x => x.NextFollowUpDate is DateTime date && date.Date == today);
        var upcomingCount = active.Count(x =>
            x.NextFollowUpDate is DateTime date &&
            date.Date > today &&
            date.Date <= today.AddDays(7));
        var unscheduledCount = active.Count(x => x.NextFollowUpDate is null);

        var atRiskValue = active
            .Where(x =>
                (x.NextFollowUpDate is DateTime followUp && followUp.Date < today) ||
                (x.ExpectedCloseDate is DateTime expected && expected.Date < today))
            .Sum(x => x.EstimatedBudget);

        var expectedCloseThisMonth = active
            .Where(x => x.ExpectedCloseDate is DateTime date &&
                        date >= monthStart &&
                        date < nextMonthStart)
            .ToList();

        var stageWeights = stages
            .Select((stage, index) => new
            {
                stage.Id,
                Weight = StageWeight(index, stages.Count)
            })
            .ToDictionary(x => x.Id, x => x.Weight);

        var weightedForecast = active.Sum(x =>
            x.EstimatedBudget * (stageWeights.TryGetValue(x.LeadStageId, out var weight) ? weight : 0.25m));

        var funnel = BuildFunnel(stages, active);
        var trend = BuildTrend(leads, converted, monthStart);
        var sources = BuildSources(leads, sourceNames);
        IReadOnlyList<CrmDashboardOwnerDto> owners = ownerId is null ? BuildOwners(leads, userNames, today) : [];
        var opportunities = BuildOpportunities(active, stageNames, sourceNames, userNames, today);
        var attention = BuildAttention(active, stageNames, userNames, today);
        var activity = await BuildActivityAsync(leads, stageNames, ownerId, cancellationToken);
        var targets = await LoadCurrentTargetsAsync(now, ownerId, cancellationToken);
        var target = BuildTarget(now, targets, wonValueThisMonth);

        var kpis = new CrmDashboardKpiDto(
            TotalLeads: leads.Count,
            ActiveLeads: active.Count,
            ConvertedLeads: converted.Count,
            ConversionRate: conversionRate,
            PipelineValue: pipelineValue,
            AverageOpenValue: averageOpenValue,
            WeightedForecast: decimal.Round(weightedForecast, 2),
            WonValue: wonValue,
            AverageDealSize: averageDealSize,
            AverageConversionDays: conversionDays.Count == 0
                ? 0
                : (int)Math.Round(conversionDays.Average()),
            NewLeadsThisMonth: newLeadsThisMonth,
            LeadGrowthPercent: Growth(newLeadsThisMonth, newLeadsLastMonth),
            WonDealsThisMonth: wonThisMonth.Count,
            WonValueThisMonth: wonValueThisMonth,
            RevenueGrowthPercent: Growth(wonValueThisMonth, wonValueLastMonth),
            OverdueFollowUps: overdue.Count,
            OverdueValue: overdueValue,
            OldestOverdueDays: oldestOverdueDays,
            DueTodayFollowUps: dueTodayCount,
            UpcomingFollowUps: upcomingCount,
            UnscheduledFollowUps: unscheduledCount,
            AtRiskValue: atRiskValue,
            ExpectedCloseThisMonthCount: expectedCloseThisMonth.Count,
            ExpectedCloseThisMonthValue: expectedCloseThisMonth.Sum(x => x.EstimatedBudget),
            UnassignedActiveLeads: active.Count(x => x.AssignedUserId is null));

        var insights = BuildInsights(kpis, sources, wonValueLastMonth, newLeadsLastMonth);

        var dashboard = new CrmDashboardDto(
            GeneratedAtUtc: now,
            Kpis: kpis,
            Target: target,
            Funnel: funnel,
            Trend: trend,
            Sources: sources,
            Owners: owners,
            Opportunities: opportunities,
            Attention: attention,
            Activity: activity,
            Insights: insights);

        _cache?.Set(tenantId, ownerId, dashboard);
        return dashboard;
    }

    private static IReadOnlyList<CrmDashboardFunnelStageDto> BuildFunnel(
        IReadOnlyList<StageSnapshot> stages,
        IReadOnlyList<LeadSnapshot> active)
    {
        if (stages.Count == 0)
        {
            return [];
        }

        var byStage = active
            .GroupBy(x => x.LeadStageId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return stages
            .Select((stage, index) =>
            {
                var rows = byStage.TryGetValue(stage.Id, out var list) ? list : [];
                var weight = StageWeight(index, stages.Count);

                return new CrmDashboardFunnelStageDto(
                    StageId: stage.Id,
                    Name: stage.Name,
                    LeadCount: rows.Count,
                    Value: rows.Sum(x => x.EstimatedBudget),
                    Share: Percent(rows.Count, active.Count),
                    StageWeight: (int)Math.Round(weight * 100m));
            })
            .ToList();
    }

    private static IReadOnlyList<CrmDashboardTrendPointDto> BuildTrend(
        IReadOnlyList<LeadSnapshot> leads,
        IReadOnlyList<LeadSnapshot> converted,
        DateTime monthStart)
    {
        var points = new List<CrmDashboardTrendPointDto>(TrendMonths);

        for (var offset = TrendMonths - 1; offset >= 0; offset--)
        {
            var start = monthStart.AddMonths(-offset);
            var end = start.AddMonths(1);
            var won = converted
                .Where(x => x.ConvertedToDealTime is DateTime time && time >= start && time < end)
                .ToList();

            points.Add(new CrmDashboardTrendPointDto(
                Label: start.ToString("MMM", CultureInfo.InvariantCulture),
                MonthLabel: start.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
                NewLeads: leads.Count(x => x.CreationTime >= start && x.CreationTime < end),
                WonDeals: won.Count,
                WonValue: won.Sum(x => x.EstimatedBudget)));
        }

        return points;
    }

    private static IReadOnlyList<CrmDashboardSourceDto> BuildSources(
        IReadOnlyList<LeadSnapshot> leads,
        IReadOnlyDictionary<Guid, string> sourceNames)
    {
        return leads
            .GroupBy(x => x.LeadSourceId)
            .Select(group =>
            {
                var rows = group.ToList();
                var won = rows.Where(x => x.IsConvertedToDeal).ToList();

                return new CrmDashboardSourceDto(
                    SourceId: group.Key,
                    Name: NameOf(sourceNames, group.Key),
                    Leads: rows.Count,
                    WonDeals: won.Count,
                    PipelineValue: rows.Where(x => !x.IsConvertedToDeal).Sum(x => x.EstimatedBudget),
                    WonValue: won.Sum(x => x.EstimatedBudget),
                    ConversionRate: Percent(won.Count, rows.Count),
                    Share: Percent(rows.Count, leads.Count));
            })
            .OrderByDescending(x => x.Leads)
            .ThenByDescending(x => x.PipelineValue)
            .Take(TopSources)
            .ToList();
    }

    private static IReadOnlyList<CrmDashboardOwnerDto> BuildOwners(
        IReadOnlyList<LeadSnapshot> leads,
        IReadOnlyDictionary<Guid, string> userNames,
        DateTime today)
    {
        return leads
            .GroupBy(x => x.AssignedUserId)
            .Select(group =>
            {
                var rows = group.ToList();
                var won = rows.Where(x => x.IsConvertedToDeal).ToList();
                var activeRows = rows.Where(x => !x.IsConvertedToDeal).ToList();

                return new CrmDashboardOwnerDto(
                    Name: OwnerName(userNames, group.Key),
                    ActiveLeads: activeRows.Count,
                    PipelineValue: activeRows.Sum(x => x.EstimatedBudget),
                    WonDeals: won.Count,
                    WonValue: won.Sum(x => x.EstimatedBudget),
                    OverdueFollowUps: activeRows.Count(x =>
                        x.NextFollowUpDate is DateTime date && date.Date < today),
                    ConversionRate: Percent(won.Count, rows.Count));
            })
            .OrderByDescending(x => x.PipelineValue)
            .ThenByDescending(x => x.WonValue)
            .ThenByDescending(x => x.ActiveLeads)
            .Take(TopOwners)
            .ToList();
    }

    private static IReadOnlyList<CrmDashboardOpportunityDto> BuildOpportunities(
        IReadOnlyList<LeadSnapshot> active,
        IReadOnlyDictionary<Guid, string> stageNames,
        IReadOnlyDictionary<Guid, string> sourceNames,
        IReadOnlyDictionary<Guid, string> userNames,
        DateTime today)
    {
        return active
            .OrderByDescending(x => x.EstimatedBudget)
            .ThenBy(x => x.ExpectedCloseDate ?? DateTime.MaxValue)
            .ThenBy(x => x.NextFollowUpDate ?? DateTime.MaxValue)
            .Take(MaxOpportunities)
            .Select(lead =>
            {
                var (label, tone) = HealthOf(lead, today);

                return new CrmDashboardOpportunityDto(
                    Id: lead.Id,
                    Name: lead.Name,
                    CompanyName: lead.CompanyName,
                    StageName: NameOf(stageNames, lead.LeadStageId),
                    SourceName: NameOf(sourceNames, lead.LeadSourceId),
                    OwnerName: OwnerName(userNames, lead.AssignedUserId),
                    EstimatedBudget: lead.EstimatedBudget,
                    ExpectedCloseDate: lead.ExpectedCloseDate,
                    NextFollowUpDate: lead.NextFollowUpDate,
                    AgeDays: Math.Max(0, (int)(today - lead.CreationTime.Date).TotalDays),
                    Health: label,
                    HealthTone: tone);
            })
            .ToList();
    }

    private static IReadOnlyList<CrmDashboardAttentionDto> BuildAttention(
        IReadOnlyList<LeadSnapshot> active,
        IReadOnlyDictionary<Guid, string> stageNames,
        IReadOnlyDictionary<Guid, string> userNames,
        DateTime today)
    {
        var tomorrow = today.AddDays(1);

        return active
            .Where(x => x.NextFollowUpDate is DateTime date && date < tomorrow)
            .OrderBy(x => x.NextFollowUpDate)
            .ThenByDescending(x => x.EstimatedBudget)
            .Take(MaxAttentionRows)
            .Select(lead =>
            {
                var date = lead.NextFollowUpDate!.Value.Date;
                var daysOverdue = (int)(today - date).TotalDays;

                return new CrmDashboardAttentionDto(
                    Id: lead.Id,
                    Name: lead.Name,
                    CompanyName: lead.CompanyName,
                    StageName: NameOf(stageNames, lead.LeadStageId),
                    OwnerName: OwnerName(userNames, lead.AssignedUserId),
                    EstimatedBudget: lead.EstimatedBudget,
                    NextFollowUpDate: date,
                    DaysOverdue: daysOverdue,
                    Severity: daysOverdue > 0 ? "overdue" : "today");
            })
            .ToList();
    }

    private async Task<IReadOnlyList<CrmDashboardActivityDto>> BuildActivityAsync(
        IReadOnlyList<LeadSnapshot> leads,
        IReadOnlyDictionary<Guid, string> stageNames,
        Guid? ownerId,
        CancellationToken cancellationToken)
    {
        var historyQuery = _db.LeadStageHistories.AsNoTracking();

        if (ownerId is Guid owner)
        {
            if (leads.Count == 0)
            {
                return [];
            }

            historyQuery = historyQuery.Where(x =>
                _db.CrmLeads.Any(lead => lead.Id == x.LeadId && lead.AssignedUserId == owner));
        }

        var history = await historyQuery
            .OrderByDescending(x => x.CreationTime)
            .Take(MaxActivityRows)
            .Select(x => new
            {
                x.LeadId,
                x.OldStageId,
                x.NewStageId,
                x.Remarks,
                x.CreationTime
            })
            .ToListAsync(cancellationToken);

        var leadNames = leads.ToDictionary(x => x.Id, x => x.Name);

        return history
            .Select(x => new CrmDashboardActivityDto(
                LeadId: x.LeadId,
                LeadName: leadNames.TryGetValue(x.LeadId, out var name) ? name : "Lead",
                FromStageName: x.OldStageId is Guid oldId ? NameOf(stageNames, oldId) : null,
                ToStageName: NameOf(stageNames, x.NewStageId),
                Remarks: string.IsNullOrWhiteSpace(x.Remarks) ? "Stage updated." : x.Remarks!,
                OccurredAtUtc: x.CreationTime))
            .ToList();
    }

    private async Task<List<decimal>> LoadCurrentTargetsAsync(
        DateTime now,
        Guid? ownerId,
        CancellationToken cancellationToken)
    {
        var query = _db.MonthlyTargets
            .AsNoTracking()
            .Where(x => x.Year == now.Year && x.Month == now.Month);

        if (ownerId is Guid owner)
        {
            query = query.Where(x => x.AssignedUserId == owner);
        }

        return await query
            .Select(x => x.TargetAmount)
            .ToListAsync(cancellationToken);
    }

    private static CrmDashboardTargetDto BuildTarget(
        DateTime now,
        IReadOnlyList<decimal> targets,
        decimal achieved)
    {
        var targetAmount = targets.Sum();
        var monthLabel = new DateTime(now.Year, now.Month, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        var daysInMonth = DateTime.DaysInMonth(now.Year, now.Month);
        var daysLeft = Math.Max(0, daysInMonth - now.Day);
        var remaining = Math.Max(0m, targetAmount - achieved);
        var attainment = Percent(achieved, targetAmount);
        var dailyPace = remaining > 0m
            ? decimal.Round(remaining / Math.Max(1, daysLeft), 2)
            : 0m;
        var (status, tone) = TargetStatus(now, targetAmount, achieved);

        string insight;
        if (targetAmount <= 0m)
        {
            insight = $"No revenue target has been set for {monthLabel} yet.";
        }
        else if (remaining <= 0m)
        {
            insight = $"{Money(achieved)} won against a {Money(targetAmount)} goal for {monthLabel}.";
        }
        else
        {
            insight = daysLeft > 0
                ? $"{Money(remaining)} remaining to reach the {Money(targetAmount)} goal for {monthLabel} " +
                  $"with {daysLeft} day(s) left ({Money(dailyPace)}/day)."
                : $"{Money(remaining)} remaining to reach the {Money(targetAmount)} goal for {monthLabel} on the final day.";
        }

        return new CrmDashboardTargetDto(
            Year: now.Year,
            Month: now.Month,
            MonthLabel: monthLabel,
            TargetAmount: targetAmount,
            AchievedAmount: achieved,
            AttainmentPercent: attainment,
            RemainingAmount: remaining,
            DailyPaceNeeded: dailyPace,
            TargetCount: targets.Count,
            DaysLeft: daysLeft,
            Status: status,
            StatusTone: tone,
            Insight: insight);
    }

    private static (string Status, string Tone) TargetStatus(DateTime now, decimal target, decimal achieved)
    {
        if (target <= 0m)
        {
            return ("No target", "muted");
        }

        if (achieved >= target)
        {
            return ("Achieved", "success");
        }

        if (now.Day <= 3)
        {
            return ("Getting started", "info");
        }

        var expectedPace = Percent(now.Day, DateTime.DaysInMonth(now.Year, now.Month));
        return Percent(achieved, target) >= expectedPace
            ? ("On track", "info")
            : ("Behind pace", "warning");
    }

    private static IReadOnlyList<CrmDashboardInsightDto> BuildInsights(
        CrmDashboardKpiDto kpis,
        IReadOnlyList<CrmDashboardSourceDto> sources,
        decimal wonValueLastMonth,
        int newLeadsLastMonth)
    {
        var insights = new List<CrmDashboardInsightDto>();

        if (kpis.TotalLeads == 0)
        {
            return
            [
                new CrmDashboardInsightDto(
                    "Start the notebook",
                    "No CRM activity yet. Capture a lead or import a sheet to light up the dashboard.",
                    "info",
                    "circle-info")
            ];
        }

        if (kpis.OverdueFollowUps > 0)
        {
            insights.Add(new CrmDashboardInsightDto(
                "Recover overdue follow-ups",
                $"{kpis.OverdueFollowUps} follow-up(s) worth {Money(kpis.OverdueValue)} are overdue. " +
                $"The oldest is {DayLabel(kpis.OldestOverdueDays)} late.",
                "critical",
                "triangle-exclamation"));
        }

        if (kpis.DueTodayFollowUps > 0)
        {
            insights.Add(new CrmDashboardInsightDto(
                "Today's follow-up load",
                $"{kpis.DueTodayFollowUps} conversation(s) are due today. Clear them before new work arrives.",
                "warning",
                "bell"));
        }

        if (kpis.UnscheduledFollowUps > 0)
        {
            insights.Add(new CrmDashboardInsightDto(
                "Schedule the next touch",
                $"{kpis.UnscheduledFollowUps} active lead(s) have no follow-up date. " +
                $"That is {PercentText(kpis.UnscheduledFollowUps, kpis.ActiveLeads)} of the open book.",
                "warning",
                "calendar-plus"));
        }

        if (kpis.WonValueThisMonth > 0 && kpis.RevenueGrowthPercent < 0)
        {
            insights.Add(new CrmDashboardInsightDto(
                "Revenue momentum dipped",
                $"Won revenue is down {Math.Abs(kpis.RevenueGrowthPercent):0.#}% versus last month " +
                $"({Money(kpis.WonValueThisMonth)} vs {Money(wonValueLastMonth)}).",
                "warning",
                "arrow-trend-down"));
        }
        else if (kpis.WonValueThisMonth > 0 && kpis.RevenueGrowthPercent > 0)
        {
            insights.Add(new CrmDashboardInsightDto(
                "Revenue momentum is up",
                $"{kpis.WonDealsThisMonth} deal(s) worth {Money(kpis.WonValueThisMonth)} closed this month, " +
                $"up {kpis.RevenueGrowthPercent:0.#}% versus last month.",
                "positive",
                "arrow-trend-up"));
        }
        else if (kpis.WonValueThisMonth > 0)
        {
            insights.Add(new CrmDashboardInsightDto(
                "Revenue is holding steady",
                $"{kpis.WonDealsThisMonth} deal(s) worth {Money(kpis.WonValueThisMonth)} closed this month, " +
                "in line with last month.",
                "info",
                "equals"));
        }

        if (kpis.NewLeadsThisMonth > 0 && kpis.LeadGrowthPercent > 0)
        {
            insights.Add(new CrmDashboardInsightDto(
                "Lead intake is growing",
                $"{kpis.NewLeadsThisMonth} lead(s) arrived this month, up " +
                $"{kpis.LeadGrowthPercent:0.#}% versus last month ({newLeadsLastMonth}).",
                "positive",
                "seedling"));
        }

        var bestSource = sources
            .Where(x => x.Leads >= 2 && x.WonDeals > 0)
            .OrderByDescending(x => x.ConversionRate)
            .ThenByDescending(x => x.WonValue)
            .FirstOrDefault();

        if (bestSource is not null)
        {
            insights.Add(new CrmDashboardInsightDto(
                "Best converting source",
                $"{bestSource.Name} converts at {bestSource.ConversionRate:0.#}% " +
                $"({bestSource.WonDeals} of {bestSource.Leads} leads).",
                "positive",
                "bullseye"));
        }

        if (kpis.UnassignedActiveLeads > 0)
        {
            insights.Add(new CrmDashboardInsightDto(
                "Close the ownership gap",
                $"{kpis.UnassignedActiveLeads} active lead(s) are unassigned. " +
                "Assign an owner so follow-ups have a home.",
                "warning",
                "user-slash"));
        }

        var topSource = sources.FirstOrDefault();

        if (topSource is not null && topSource.Share >= 45m)
        {
            insights.Add(new CrmDashboardInsightDto(
                "Lead source concentration",
                $"{topSource.Name} supplies {topSource.Share:0.#}% of all leads. " +
                "A second channel would reduce acquisition risk.",
                "info",
                "chart-pie"));
        }

        if (kpis.ExpectedCloseThisMonthCount > 0)
        {
            insights.Add(new CrmDashboardInsightDto(
                "Expected closes this month",
                $"{kpis.ExpectedCloseThisMonthCount} lead(s) worth " +
                $"{Money(kpis.ExpectedCloseThisMonthValue)} have a close date in this month. " +
                $"Stage-weighted forecast: {Money(kpis.WeightedForecast)}.",
                "info",
                "flag-checkered"));
        }

        if (insights.Count == 0)
        {
            insights.Add(new CrmDashboardInsightDto(
                "Everything is on track",
                "No overdue follow-ups, no unscheduled leads and no ownership gaps. " +
                "Keep the pipeline moving.",
                "positive",
                "circle-check"));
        }

        return insights.Take(MaxInsights).ToList();
    }

    private static (string Label, string Tone) HealthOf(LeadSnapshot lead, DateTime today)
    {
        if (lead.NextFollowUpDate is DateTime followUp && followUp.Date < today)
        {
            return ("Overdue", "danger");
        }

        if (lead.NextFollowUpDate is DateTime due && due.Date == today)
        {
            return ("Due today", "warning");
        }

        if (lead.ExpectedCloseDate is DateTime expected && expected.Date < today)
        {
            return ("Close date passed", "danger");
        }

        if (lead.NextFollowUpDate is null)
        {
            return ("No follow-up", "muted");
        }

        if (lead.NextFollowUpDate is DateTime soon && soon.Date <= today.AddDays(7))
        {
            return ("Due soon", "info");
        }

        return ("On track", "success");
    }

    /// <summary>
    /// Progressive stage weighting: the first configured stage is worth 10% and
    /// the last stage 90%. The forecast therefore grows as leads advance.
    /// </summary>
    private static decimal StageWeight(int index, int count) =>
        count <= 1 ? 0.5m : 0.1m + (0.8m * index / (count - 1));

    private static decimal Percent(decimal part, decimal whole) =>
        whole <= 0m ? 0m : part * 100m / whole;

    private static string PercentText(int part, int whole) =>
        Percent(part, whole).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    private static decimal Growth(decimal current, decimal previous) =>
        previous > 0
            ? Math.Round((current - previous) * 100m / previous, 1)
            : current > 0
                ? 100m
                : 0m;

    private static string Money(decimal value) =>
        "$" + value.ToString("N0", CultureInfo.InvariantCulture);

    private static string DayLabel(int days) => days == 1 ? "1 day" : $"{days} days";

    private static string NameOf(IReadOnlyDictionary<Guid, string> lookup, Guid id) =>
        lookup.TryGetValue(id, out var name) ? name : "-";

    private static string OwnerName(IReadOnlyDictionary<Guid, string> userNames, Guid? id) =>
        id is Guid userId && userNames.TryGetValue(userId, out var name) ? name : "Unassigned";

    private sealed record LeadSnapshot(
        Guid Id,
        string Name,
        string CompanyName,
        decimal EstimatedBudget,
        DateTime? ExpectedCloseDate,
        DateTime? NextFollowUpDate,
        Guid LeadStageId,
        Guid LeadSourceId,
        Guid? AssignedUserId,
        bool IsConvertedToDeal,
        DateTime? ConvertedToDealTime,
        DateTime CreationTime);

    private sealed record StageSnapshot(Guid Id, string Name);
}
