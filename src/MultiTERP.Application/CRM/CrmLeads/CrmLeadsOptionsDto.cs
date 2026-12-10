namespace MultiTERP.Application.CRM;

public sealed record LeadOptionDto(Guid Id, string Name);

public sealed record CrmLeadsOptionsDto(
    IReadOnlyList<LeadOptionDto> CustomerTypes,
    IReadOnlyList<LeadOptionDto> LeadSources,
    IReadOnlyList<LeadOptionDto> LeadStages,
    IReadOnlyList<LeadOptionDto> Services,
    IReadOnlyList<LeadOptionDto> Users);
