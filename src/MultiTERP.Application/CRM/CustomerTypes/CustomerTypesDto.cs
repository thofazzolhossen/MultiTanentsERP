namespace MultiTERP.Application.CRM;

public sealed record CustomerTypesDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreationTime);
