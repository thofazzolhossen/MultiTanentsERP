namespace MultiTERP.Application.HRM.DTOs;

public sealed record ShiftDto(
    Guid Id,
    string Name,
    string Code,
    TimeSpan StartTime,
    TimeSpan EndTime,
    string? Description,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class ShiftRequest : OrganizationScopedRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
