namespace MultiTERP.Application.CRM;

public sealed record LeadStageHistoriesDto(
    Guid Id,
    Guid LeadId,
    string LeadName,
    Guid? OldStageId,
    string? OldStageName,
    Guid NewStageId,
    string NewStageName,
    string? Remarks,
    DateTime CreationTime,
    string? CreatorName);
