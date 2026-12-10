namespace MultiTERP.Application.CRM;

public sealed record SalesPipelinesDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreationTime);
