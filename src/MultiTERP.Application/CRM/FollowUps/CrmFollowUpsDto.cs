namespace MultiTERP.Application.CRM;

/// <summary>Aggregated counters that drive the follow-up KPI cards.</summary>
public sealed record CrmFollowUpsSummaryDto(
    int TotalActive,
    int OverdueCount,
    int DueTodayCount,
    int UpcomingCount,
    int LaterCount,
    int UnscheduledCount,
    decimal OverdueValue,
    decimal PipelineValue,
    int OldestOverdueDays,
    DateTime GeneratedAtUtc);

/// <summary>
/// A single lead in the priority-ranked follow-up queue. The smart fields
/// (<see cref="Bucket"/>, <see cref="PriorityScore"/>, <see cref="SuggestedAction"/>)
/// are computed from the lead's follow-up date, value, age and ownership.
/// </summary>
public sealed record CrmFollowUpDto(
    Guid Id,
    string Name,
    string CompanyName,
    string Email,
    string Phone,
    decimal EstimatedBudget,
    DateTime? NextFollowUpDate,
    DateTime? ExpectedCloseDate,
    string? Remarks,
    Guid LeadStageId,
    string LeadStageName,
    string LeadSourceName,
    Guid? AssignedUserId,
    string? AssignedUserName,
    DateTime CreationTime,
    string Bucket,
    string Status,
    int? DaysUntilFollowUp,
    int PriorityScore,
    string PriorityLabel,
    string SuggestedAction);

/// <summary>The full follow-up board: summary counters plus the ranked rows.</summary>
public sealed record CrmFollowUpsBoardDto(
    CrmFollowUpsSummaryDto Summary,
    IReadOnlyList<CrmFollowUpDto> Rows);

/// <summary>Reschedule a lead's next follow-up and optionally append a note to its remarks.</summary>
public sealed record CrmFollowUpUpdateRequest(
    DateTime? NextFollowUpDate,
    string? Note);
