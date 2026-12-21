namespace MultiTERP.Application.HRM.DTOs;

public sealed record SectionDto(
    Guid Id,
    Guid DepartmentId,
    string? DepartmentName,
    string Name,
    string Code,
    string? Description,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class SectionRequest
{
    public Guid DepartmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
