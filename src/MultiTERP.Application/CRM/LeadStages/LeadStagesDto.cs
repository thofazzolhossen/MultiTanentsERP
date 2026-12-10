namespace MultiTERP.Application.CRM;

public sealed record LeadStagesDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreationTime);
