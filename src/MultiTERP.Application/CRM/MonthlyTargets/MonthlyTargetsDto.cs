namespace MultiTERP.Application.CRM;

/// <summary>A monthly revenue target for one owner, with live achievement figures.</summary>
public sealed record MonthlyTargetDto(
    Guid Id,
    int Year,
    int Month,
    Guid AssignedUserId,
    string OwnerName,
    string MonthLabel,
    decimal TargetAmount,
    decimal AchievedAmount,
    decimal AttainmentPercent,
    decimal RemainingAmount,
    int WonDeals,
    string Status,
    string StatusTone,
    string? Notes,
    bool IsCurrentMonth,
    DateTime CreationTime);

/// <summary>Current-month team goal, pace and achievement shown in the page hero.</summary>
public sealed record MonthlyTargetSummaryDto(
    int Year,
    int Month,
    int TargetCount,
    string MonthLabel,
    decimal TargetAmount,
    decimal AchievedAmount,
    decimal AttainmentPercent,
    decimal RemainingAmount,
    decimal DailyPaceNeeded,
    int WonDeals,
    int DaysInMonth,
    int DaysElapsed,
    int DaysLeft,
    decimal ExpectedPacePercent,
    string Status,
    string StatusTone,
    string Insight,
    decimal PreviousMonthTarget,
    decimal PreviousMonthAchieved,
    decimal PreviousMonthAttainmentPercent);

/// <summary>A tenant user who can own a monthly target.</summary>
public sealed record MonthlyTargetOwnerDto(
    Guid Id,
    string Name,
    string Email);

/// <summary>Everything the Monthly Target page needs on first render.</summary>
public sealed record MonthlyTargetsPageDto(
    MonthlyTargetSummaryDto Summary,
    IReadOnlyList<MonthlyTargetOwnerDto> Owners,
    Guid? DefaultOwnerId);
