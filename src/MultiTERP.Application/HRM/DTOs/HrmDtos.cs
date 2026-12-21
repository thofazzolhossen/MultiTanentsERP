namespace MultiTERP.Application.HRM.DTOs;

public sealed record DepartmentDto(
    Guid Id,
    string Name,
    string Code,
    string? Description,
    int EmployeeCount,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class DepartmentRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record EmployeeDto(
    Guid Id,
    string EmployeeNo,
    string FirstName,
    string LastName,
    string Email,
    string? Designation,
    Guid? DepartmentId,
    string? DepartmentName,
    DateTime JoinedOn,
    decimal? MonthlySalary,
    bool IsActive);

public sealed class EmployeeRequest
{
    public string EmployeeNo { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public Guid? DepartmentId { get; set; }
    public DateTime JoinedOn { get; set; } = DateTime.UtcNow.Date;
    public decimal? MonthlySalary { get; set; }
    public bool IsActive { get; set; } = true;
}
