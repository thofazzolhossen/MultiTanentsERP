namespace MultiTERP.Application.CRM;

public sealed record ServicesDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreationTime);
