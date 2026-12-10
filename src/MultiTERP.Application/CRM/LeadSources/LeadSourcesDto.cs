namespace MultiTERP.Application.CRM;

public sealed record LeadSourcesDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreationTime);
