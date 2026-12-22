using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

public sealed class Employee : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    // Identity and personal information.
    public string EmployeeNo { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string? PreferredName { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? MaritalStatus { get; set; }
    public string? BloodGroup { get; set; }
    public string? Nationality { get; set; }
    public string? Religion { get; set; }
    public string? NationalId { get; set; }
    public string? PassportNumber { get; set; }
    public DateTime? PassportExpiryDate { get; set; }

    // Contact information.
    public string Email { get; set; } = string.Empty;
    public string? PersonalEmail { get; set; }
    public string? PhoneNumber { get; set; }
    public string? AlternatePhone { get; set; }
    public string? PresentAddress { get; set; }
    public string? PresentCity { get; set; }
    public string? PresentState { get; set; }
    public string? PresentPostalCode { get; set; }
    public string? PresentCountry { get; set; }
    public string? PermanentAddress { get; set; }
    public string? PermanentCity { get; set; }
    public string? PermanentState { get; set; }
    public string? PermanentPostalCode { get; set; }
    public string? PermanentCountry { get; set; }
    public string? WorkLocation { get; set; }

    // Employment information.
    public string? Designation { get; set; }
    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public Guid? SectionId { get; set; }
    public Section? Section { get; set; }
    public Guid? DesignationId { get; set; }
    public Designation? DesignationRecord { get; set; }
    public Guid? JobGradeId { get; set; }
    public JobGrade? JobGradeRecord { get; set; }
    public Guid? EmployeeTypeId { get; set; }
    public EmployeeType? EmployeeTypeRecord { get; set; }
    public Guid? ShiftId { get; set; }
    public Shift? ShiftRecord { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? ReportingToId { get; set; }
    public Employee? ReportingTo { get; set; }
    public DateTime JoinedOn { get; set; } = DateTime.UtcNow.Date;
    public DateTime? ConfirmationDate { get; set; }
    public DateTime? ProbationEndDate { get; set; }
    public DateTime? ContractStartDate { get; set; }
    public DateTime? ContractEndDate { get; set; }
    public DateTime? ResignationDate { get; set; }
    public DateTime? TerminationDate { get; set; }
    public string? TerminationReason { get; set; }
    public string EmploymentStatus { get; set; } = "Active";
    public decimal? MonthlySalary { get; set; }
    public bool IsActive { get; set; } = true;
    public string? PhotoPath { get; set; }

    // Bank, statutory and insurance information.
    public string? BankName { get; set; }
    public string? BankAccountTitle { get; set; }
    public string? BankAccountNumber { get; set; }
    public string? BankBranch { get; set; }
    public string? BankRoutingNumber { get; set; }
    public string? BankSwiftCode { get; set; }
    public string? BankIban { get; set; }
    public string? TaxIdentifier { get; set; }
    public string? SocialSecurityNumber { get; set; }
    public string? ProvidentFundNumber { get; set; }
    public string? PensionNumber { get; set; }
    public string? HealthInsuranceProvider { get; set; }
    public string? HealthInsurancePolicyNumber { get; set; }
    public DateTime? HealthInsuranceExpiryDate { get; set; }
    public string? Remarks { get; set; }

    public ICollection<EmployeeEducation> Educations { get; set; } = new List<EmployeeEducation>();
    public ICollection<EmployeeAcademicRecord> AcademicRecords { get; set; } = new List<EmployeeAcademicRecord>();
    public ICollection<EmployeeEmploymentRecord> EmploymentRecords { get; set; } = new List<EmployeeEmploymentRecord>();
    public ICollection<EmployeeParent> Parents { get; set; } = new List<EmployeeParent>();
    public ICollection<EmployeeJobResponsibility> JobResponsibilities { get; set; } = new List<EmployeeJobResponsibility>();
    public ICollection<EmployeeSalaryDetail> SalaryDetails { get; set; } = new List<EmployeeSalaryDetail>();
    public ICollection<EmployeeChild> Children { get; set; } = new List<EmployeeChild>();
    public ICollection<EmployeeEmergencyContact> EmergencyContacts { get; set; } = new List<EmployeeEmergencyContact>();
    public ICollection<EmployeeFile> Files { get; set; } = new List<EmployeeFile>();
}
