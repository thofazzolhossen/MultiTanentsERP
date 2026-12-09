namespace MultiTERP.Application.CRM.DTOs;

public sealed record CustomerTypesDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreationTime);

public sealed class CustomerTypesRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
