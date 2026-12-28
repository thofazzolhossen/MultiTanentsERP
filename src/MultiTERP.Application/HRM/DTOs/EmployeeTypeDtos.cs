namespace MultiTERP.Application.HRM.DTOs;

public sealed record EmployeeTypeDto(
    Guid Id,
    string Name,
    string Code,
    string? Description,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeeTypeRequest : OrganizationScopedRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
