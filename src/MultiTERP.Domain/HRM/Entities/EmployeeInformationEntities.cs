using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

public abstract partial class EmployeeChildEntity : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
}

public sealed partial class EmployeeEducation : EmployeeChildEntity
{
    public string Qualification { get; set; } = string.Empty;
    public string? Institution { get; set; }
    public string? FieldOfStudy { get; set; }
    public string? Grade { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsCompleted { get; set; } = true;
    public string? Remarks { get; set; }
}

public sealed partial class EmployeeAcademicRecord : EmployeeChildEntity
{
    public string Examination { get; set; } = string.Empty;
    public string? BoardOrUniversity { get; set; }
    public string? Institution { get; set; }
    public int? PassingYear { get; set; }
    public string? RollNumber { get; set; }
    public string? GradeOrPercentage { get; set; }
    public string? Subjects { get; set; }
    public string? Remarks { get; set; }
}

public sealed partial class EmployeeEmploymentRecord : EmployeeChildEntity
{
    public string CompanyName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public string? Department { get; set; }
    public string? EmploymentType { get; set; }
    public string? Location { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal? LastSalary { get; set; }
    public string? ReportingTo { get; set; }
    public string? ReasonForLeaving { get; set; }
    public bool IsCurrent { get; set; }
    public string? Remarks { get; set; }
}

public sealed partial class EmployeeParent : EmployeeChildEntity
{
    public string Relationship { get; set; } = "Father";
    public string Name { get; set; } = string.Empty;
    public string? Occupation { get; set; }
    public string? Organization { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? NationalId { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public bool IsPrimary { get; set; }
    public string? Remarks { get; set; }
}

public sealed partial class EmployeeJobResponsibility : EmployeeChildEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Kpi { get; set; }
    public string? Priority { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsCurrent { get; set; } = true;
    public string? Remarks { get; set; }
}

public sealed partial class EmployeeSalaryDetail : EmployeeChildEntity
{
    public DateTime? EffectiveDate { get; set; }
    public decimal? BasicSalary { get; set; }
    public decimal? HouseAllowance { get; set; }
    public decimal? MedicalAllowance { get; set; }
    public decimal? TransportAllowance { get; set; }
    public decimal? OtherAllowance { get; set; }
    public decimal? GrossSalary { get; set; }
    public decimal? TaxAmount { get; set; }
    public decimal? OtherDeductions { get; set; }
    public decimal? NetSalary { get; set; }
    public string Currency { get; set; } = "USD";
    public string? PayFrequency { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Notes { get; set; }
}

public sealed partial class EmployeeChild : EmployeeChildEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? SchoolOrOccupation { get; set; }
    public string? NationalId { get; set; }
    public bool IsDependent { get; set; } = true;
    public string? Remarks { get; set; }
}

public sealed partial class EmployeeEmergencyContact : EmployeeChildEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Relationship { get; set; }
    public string? Phone { get; set; }
    public string? AlternatePhone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public bool IsPrimary { get; set; }
    public string? Remarks { get; set; }
}

public sealed partial class EmployeeFile : EmployeeChildEntity
{
    public string Title { get; set; } = string.Empty;
    public string? DocumentType { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long FileSize { get; set; }
    public byte[] FileContent { get; set; } = Array.Empty<byte>();
    public string? Remarks { get; set; }
}
