using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

public sealed partial class EmployeeTransfer : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public DateTime TransferDate { get; set; } = DateTime.UtcNow.Date;

    public Guid? FromBranchId { get; set; }
    public Branch? FromBranch { get; set; }
    public Guid? ToBranchId { get; set; }
    public Branch? ToBranch { get; set; }

    public Guid? FromDepartmentId { get; set; }
    public Department? FromDepartment { get; set; }
    public Guid? ToDepartmentId { get; set; }
    public Department? ToDepartment { get; set; }

    public Guid? FromSectionId { get; set; }
    public Section? FromSection { get; set; }
    public Guid? ToSectionId { get; set; }
    public Section? ToSection { get; set; }

    public Guid? FromDesignationId { get; set; }
    public Designation? FromDesignation { get; set; }
    public Guid? ToDesignationId { get; set; }
    public Designation? ToDesignation { get; set; }

    public string? Reason { get; set; }
    public string? Remarks { get; set; }
}

public sealed partial class EmployeePromotion : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public DateTime EffectiveDate { get; set; } = DateTime.UtcNow.Date;

    public Guid? FromDesignationId { get; set; }
    public Designation? FromDesignation { get; set; }
    public Guid? ToDesignationId { get; set; }
    public Designation? ToDesignation { get; set; }

    public Guid? FromJobGradeId { get; set; }
    public JobGrade? FromJobGrade { get; set; }
    public Guid? ToJobGradeId { get; set; }
    public JobGrade? ToJobGrade { get; set; }

    public decimal? PreviousSalary { get; set; }
    public decimal? NewSalary { get; set; }
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
}

public sealed partial class EmployeeTermination : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public DateTime TerminationDate { get; set; } = DateTime.UtcNow.Date;
    public string TerminationType { get; set; } = "Termination";
    public string? Reason { get; set; }
    public bool IsEligibleForRehire { get; set; }
    public string? Remarks { get; set; }
}

public sealed partial class EmployeeNominee : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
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
    public string? PhotoPath { get; set; }
    public string? Remarks { get; set; }
}
