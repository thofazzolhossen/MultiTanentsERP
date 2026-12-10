namespace MultiTERP.Application.CRM;

public sealed record LeadStageHistoriesOptionDto(Guid Id, string Name);

public sealed record LeadStageHistoriesOptionsDto(
    IReadOnlyList<LeadStageHistoriesOptionDto> Leads,
    IReadOnlyList<LeadStageHistoriesOptionDto> Stages);
