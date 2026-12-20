namespace MultiTERP.Application.CRM;

/// <summary>
/// The complete CRM dashboard payload. Every collection is computed from the
/// tenant's live leads, so the view never renders stale derived state.
/// </summary>
public sealed record CrmDashboardDto(
    DateTime GeneratedAtUtc,
    CrmDashboardKpiDto Kpis,
    CrmDashboardTargetDto Target,
    IReadOnlyList<CrmDashboardFunnelStageDto> Funnel,
    IReadOnlyList<CrmDashboardTrendPointDto> Trend,
    IReadOnlyList<CrmDashboardSourceDto> Sources,
    IReadOnlyList<CrmDashboardOwnerDto> Owners,
    IReadOnlyList<CrmDashboardOpportunityDto> Opportunities,
    IReadOnlyList<CrmDashboardAttentionDto> Attention,
    IReadOnlyList<CrmDashboardActivityDto> Activity,
    IReadOnlyList<CrmDashboardInsightDto> Insights);

/// <summary>Headline counters and momentum figures shown across the dashboard.</summary>
public sealed record CrmDashboardKpiDto(
    int TotalLeads,
    int ActiveLeads,
    int ConvertedLeads,
    decimal ConversionRate,
    decimal PipelineValue,
    decimal AverageOpenValue,
    decimal WeightedForecast,
    decimal WonValue,
    decimal AverageDealSize,
    int AverageConversionDays,
    int NewLeadsThisMonth,
    decimal LeadGrowthPercent,
    int WonDealsThisMonth,
    decimal WonValueThisMonth,
    decimal RevenueGrowthPercent,
    int OverdueFollowUps,
    decimal OverdueValue,
    int OldestOverdueDays,
    int DueTodayFollowUps,
    int UpcomingFollowUps,
    int UnscheduledFollowUps,
    decimal AtRiskValue,
    int ExpectedCloseThisMonthCount,
    decimal ExpectedCloseThisMonthValue,
    int UnassignedActiveLeads);

/// <summary>Current-month revenue goal progress for the team or one sales owner.</summary>
public sealed record CrmDashboardTargetDto(
    int Year,
    int Month,
    string MonthLabel,
    decimal TargetAmount,
    decimal AchievedAmount,
    decimal AttainmentPercent,
    decimal RemainingAmount,
    decimal DailyPaceNeeded,
    int TargetCount,
    int DaysLeft,
    string Status,
    string StatusTone,
    string Insight);

/// <summary>One step of the stage funnel. <paramref name="StageWeight"/> is the
/// progression weight used to build the stage-weighted forecast.</summary>
public sealed record CrmDashboardFunnelStageDto(
    Guid StageId,
    string Name,
    int LeadCount,
    decimal Value,
    decimal Share,
    int StageWeight);

/// <summary>Leads created and deals won for a single month.</summary>
public sealed record CrmDashboardTrendPointDto(
    string Label,
    string MonthLabel,
    int NewLeads,
    int WonDeals,
    decimal WonValue);

/// <summary>Acquisition performance for a lead source.</summary>
public sealed record CrmDashboardSourceDto(
    Guid SourceId,
    string Name,
    int Leads,
    int WonDeals,
    decimal PipelineValue,
    decimal WonValue,
    decimal ConversionRate,
    decimal Share);

/// <summary>Sales ownership performance.</summary>
public sealed record CrmDashboardOwnerDto(
    string Name,
    int ActiveLeads,
    decimal PipelineValue,
    int WonDeals,
    decimal WonValue,
    int OverdueFollowUps,
    decimal ConversionRate);

/// <summary>A high-value open lead surfaced as an opportunity to work next.</summary>
public sealed record CrmDashboardOpportunityDto(
    Guid Id,
    string Name,
    string CompanyName,
    string StageName,
    string SourceName,
    string OwnerName,
    decimal EstimatedBudget,
    DateTime? ExpectedCloseDate,
    DateTime? NextFollowUpDate,
    int AgeDays,
    string Health,
    string HealthTone);

/// <summary>An overdue or due-today follow-up that needs action now.</summary>
public sealed record CrmDashboardAttentionDto(
    Guid Id,
    string Name,
    string CompanyName,
    string StageName,
    string OwnerName,
    decimal EstimatedBudget,
    DateTime NextFollowUpDate,
    int DaysOverdue,
    string Severity);

/// <summary>A recent stage movement in the sales pipeline.</summary>
public sealed record CrmDashboardActivityDto(
    Guid LeadId,
    string LeadName,
    string? FromStageName,
    string ToStageName,
    string Remarks,
    DateTime OccurredAtUtc);

/// <summary>A generated recommendation. Tone maps to the dashboard colour palette.</summary>
public sealed record CrmDashboardInsightDto(
    string Title,
    string Message,
    string Tone,
    string Icon);
