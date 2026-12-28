namespace MultiTERP.Application.HRM.DTOs;

public sealed record EmployeeMovementEmployeeDto(
    Guid Id,
    string EmployeeNo,
    string Name,
    Guid? BranchId,
    string? BranchName,
    Guid? DepartmentId,
    string? DepartmentName,
    Guid? SectionId,
    string? SectionName,
    Guid? DesignationId,
    string? DesignationName,
    Guid? JobGradeId,
    string? JobGradeName,
    decimal? MonthlySalary,
    string EmploymentStatus,
    bool IsActive);

public sealed record EmployeeMovementLookupsDto(
    IReadOnlyList<EmployeeMovementEmployeeDto> Employees,
    IReadOnlyList<HrmOptionDto> Branches,
    IReadOnlyList<HrmOptionDto> Departments,
    IReadOnlyList<HrmOptionDto> Sections,
    IReadOnlyList<HrmOptionDto> Designations,
    IReadOnlyList<HrmOptionDto> JobGrades);

public sealed record EmployeeTransferDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    DateTime TransferDate,
    Guid? FromBranchId,
    string? FromBranchName,
    Guid? ToBranchId,
    string? ToBranchName,
    Guid? FromDepartmentId,
    string? FromDepartmentName,
    Guid? ToDepartmentId,
    string? ToDepartmentName,
    Guid? FromSectionId,
    string? FromSectionName,
    Guid? ToSectionId,
    string? ToSectionName,
    Guid? FromDesignationId,
    string? FromDesignationName,
    Guid? ToDesignationId,
    string? ToDesignationName,
    string? Reason,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeeTransferRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public DateTime TransferDate { get; set; } = DateTime.UtcNow.Date;
    public Guid? FromBranchId { get; set; }
    public Guid? ToBranchId { get; set; }
    public Guid? FromDepartmentId { get; set; }
    public Guid? ToDepartmentId { get; set; }
    public Guid? FromSectionId { get; set; }
    public Guid? ToSectionId { get; set; }
    public Guid? FromDesignationId { get; set; }
    public Guid? ToDesignationId { get; set; }
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
}

public sealed record EmployeePromotionDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    DateTime EffectiveDate,
    Guid? FromDesignationId,
    string? FromDesignationName,
    Guid? ToDesignationId,
    string? ToDesignationName,
    Guid? FromJobGradeId,
    string? FromJobGradeName,
    Guid? ToJobGradeId,
    string? ToJobGradeName,
    decimal? PreviousSalary,
    decimal? NewSalary,
    string? Reason,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeePromotionRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public DateTime EffectiveDate { get; set; } = DateTime.UtcNow.Date;
    public Guid? FromDesignationId { get; set; }
    public Guid? ToDesignationId { get; set; }
    public Guid? FromJobGradeId { get; set; }
    public Guid? ToJobGradeId { get; set; }
    public decimal? PreviousSalary { get; set; }
    public decimal? NewSalary { get; set; }
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
}

public sealed record EmployeeTerminationDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    DateTime TerminationDate,
    string TerminationType,
    string? Reason,
    bool IsEligibleForRehire,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeeTerminationRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public DateTime TerminationDate { get; set; } = DateTime.UtcNow.Date;
    public string TerminationType { get; set; } = "Termination";
    public string? Reason { get; set; }
    public bool IsEligibleForRehire { get; set; }
    public string? Remarks { get; set; }
}

public sealed record EmployeeNomineeDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string Name,
    string Relationship,
    DateTime? DateOfBirth,
    string? Gender,
    string? NationalId,
    string? Phone,
    string? Email,
    string? Address,
    decimal? SharePercentage,
    bool IsPrimary,
    string? PhotoPath,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeeNomineeRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Relationship { get; set; } = "Spouse";
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? NationalId { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public decimal? SharePercentage { get; set; }
    public bool IsPrimary { get; set; }
    public bool RemovePhoto { get; set; }
    public string? Remarks { get; set; }
}
