namespace MultiTERP.Application.HRM.DTOs;

public sealed record HrmOptionDto(Guid Id, string Name, string? Code);

public sealed record EmployeeManagerOptionDto(Guid Id, string EmployeeNo, string Name);

public sealed record EmployeeInformationLookupsDto(
    IReadOnlyList<HrmOptionDto> Departments,
    IReadOnlyList<HrmOptionDto> Sections,
    IReadOnlyList<HrmOptionDto> Designations,
    IReadOnlyList<HrmOptionDto> JobGrades,
    IReadOnlyList<HrmOptionDto> EmployeeTypes,
    IReadOnlyList<HrmOptionDto> Shifts,
    IReadOnlyList<HrmOptionDto> Branches,
    IReadOnlyList<EmployeeManagerOptionDto> Managers);

public sealed record EmployeeInformationListDto(
    Guid Id,
    string EmployeeNo,
    string FullName,
    string Email,
    string? PhoneNumber,
    string? DepartmentName,
    string? DesignationName,
    string? BranchName,
    string? EmployeeTypeName,
    string EmploymentStatus,
    bool IsActive,
    string? PhotoPath,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed record EmployeeEducationDto(
    Guid Id,
    string Qualification,
    string? Institution,
    string? FieldOfStudy,
    string? Grade,
    DateTime? StartDate,
    DateTime? EndDate,
    bool IsCompleted,
    string? Remarks);

public sealed record EmployeeAcademicRecordDto(
    Guid Id,
    string Examination,
    string? BoardOrUniversity,
    string? Institution,
    int? PassingYear,
    string? RollNumber,
    string? GradeOrPercentage,
    string? Subjects,
    string? Remarks);

public sealed record EmployeeEmploymentRecordDto(
    Guid Id,
    string CompanyName,
    string? JobTitle,
    string? Department,
    string? EmploymentType,
    string? Location,
    DateTime? StartDate,
    DateTime? EndDate,
    decimal? LastSalary,
    string? ReportingTo,
    string? ReasonForLeaving,
    bool IsCurrent,
    string? Remarks);

public sealed record EmployeeParentDto(
    Guid Id,
    string Relationship,
    string Name,
    string? Occupation,
    string? Organization,
    string? Phone,
    string? Email,
    string? Address,
    string? NationalId,
    DateTime? DateOfBirth,
    bool IsPrimary,
    string? Remarks);

public sealed record EmployeeJobResponsibilityDto(
    Guid Id,
    string Title,
    string? Description,
    string? Kpi,
    string? Priority,
    DateTime? StartDate,
    DateTime? EndDate,
    bool IsCurrent,
    string? Remarks);

public sealed record EmployeeSalaryDetailDto(
    Guid Id,
    DateTime? EffectiveDate,
    decimal? BasicSalary,
    decimal? HouseAllowance,
    decimal? MedicalAllowance,
    decimal? TransportAllowance,
    decimal? OtherAllowance,
    decimal? GrossSalary,
    decimal? TaxAmount,
    decimal? OtherDeductions,
    decimal? NetSalary,
    string Currency,
    string? PayFrequency,
    string? PaymentMethod,
    string? Notes);

public sealed record EmployeeChildDto(
    Guid Id,
    string Name,
    string? Gender,
    DateTime? DateOfBirth,
    string? SchoolOrOccupation,
    string? NationalId,
    bool IsDependent,
    string? Remarks);

public sealed record EmployeeEmergencyContactDto(
    Guid Id,
    string Name,
    string? Relationship,
    string? Phone,
    string? AlternatePhone,
    string? Email,
    string? Address,
    bool IsPrimary,
    string? Remarks);

public sealed record EmployeeFileDto(
    Guid Id,
    string Title,
    string? DocumentType,
    string FileName,
    string ContentType,
    long FileSize,
    string? Remarks,
    DateTime UploadedOn);

public sealed record EmployeeFileDownloadDto(
    Guid Id,
    string FileName,
    string ContentType,
    byte[] Content);

public sealed record EmployeeFileUploadData(
    string Title,
    string? DocumentType,
    string FileName,
    string ContentType,
    long FileSize,
    string? Remarks,
    byte[] Content);

public sealed record EmployeeInformationDetailDto(
    Guid Id,
    string EmployeeNo,
    string FirstName,
    string? MiddleName,
    string LastName,
    string? PreferredName,
    DateTime? DateOfBirth,
    string? Gender,
    string? MaritalStatus,
    string? BloodGroup,
    string? Nationality,
    string? Religion,
    string? NationalId,
    string? PassportNumber,
    DateTime? PassportExpiryDate,
    string Email,
    string? PersonalEmail,
    string? PhoneNumber,
    string? AlternatePhone,
    string? PresentAddress,
    string? PresentCity,
    string? PresentState,
    string? PresentPostalCode,
    string? PresentCountry,
    string? PermanentAddress,
    string? PermanentCity,
    string? PermanentState,
    string? PermanentPostalCode,
    string? PermanentCountry,
    string? WorkLocation,
    Guid? DepartmentId,
    string? DepartmentName,
    Guid? SectionId,
    string? SectionName,
    Guid? DesignationId,
    string? DesignationName,
    Guid? JobGradeId,
    string? JobGradeName,
    Guid? EmployeeTypeId,
    string? EmployeeTypeName,
    Guid? ShiftId,
    string? ShiftName,
    Guid? BranchId,
    string? BranchName,
    Guid? ReportingToId,
    string? ReportingToName,
    DateTime JoinedOn,
    DateTime? ConfirmationDate,
    DateTime? ProbationEndDate,
    DateTime? ContractStartDate,
    DateTime? ContractEndDate,
    DateTime? ResignationDate,
    DateTime? TerminationDate,
    string? TerminationReason,
    string EmploymentStatus,
    decimal? MonthlySalary,
    bool IsActive,
    string? PhotoPath,
    string? BankName,
    string? BankAccountTitle,
    string? BankAccountNumber,
    string? BankBranch,
    string? BankRoutingNumber,
    string? BankSwiftCode,
    string? BankIban,
    string? TaxIdentifier,
    string? SocialSecurityNumber,
    string? ProvidentFundNumber,
    string? PensionNumber,
    string? HealthInsuranceProvider,
    string? HealthInsurancePolicyNumber,
    DateTime? HealthInsuranceExpiryDate,
    string? Remarks,
    IReadOnlyList<EmployeeEducationDto> Educations,
    IReadOnlyList<EmployeeAcademicRecordDto> AcademicRecords,
    IReadOnlyList<EmployeeEmploymentRecordDto> EmploymentRecords,
    IReadOnlyList<EmployeeParentDto> Parents,
    IReadOnlyList<EmployeeJobResponsibilityDto> JobResponsibilities,
    IReadOnlyList<EmployeeSalaryDetailDto> SalaryDetails,
    IReadOnlyList<EmployeeChildDto> Children,
    IReadOnlyList<EmployeeEmergencyContactDto> EmergencyContacts,
    IReadOnlyList<EmployeeFileDto> Files);

public sealed class EmployeeInformationRequest : OrganizationScopedRequest
{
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
    public Guid? DesignationId { get; set; }
    public Guid? JobGradeId { get; set; }
    public Guid? EmployeeTypeId { get; set; }
    public Guid? ShiftId { get; set; }
    public Guid? ReportingToId { get; set; }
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

    public List<EmployeeEducationRequest> Educations { get; set; } = [];
    public List<EmployeeAcademicRecordRequest> AcademicRecords { get; set; } = [];
    public List<EmployeeEmploymentRecordRequest> EmploymentRecords { get; set; } = [];
    public List<EmployeeParentRequest> Parents { get; set; } = [];
    public List<EmployeeJobResponsibilityRequest> JobResponsibilities { get; set; } = [];
    public List<EmployeeSalaryDetailRequest> SalaryDetails { get; set; } = [];
    public List<EmployeeChildRequest> Children { get; set; } = [];
    public List<EmployeeEmergencyContactRequest> EmergencyContacts { get; set; } = [];
}

public sealed class EmployeeEducationRequest : OrganizationScopedRequest
{
    public string? Qualification { get; set; }
    public string? Institution { get; set; }
    public string? FieldOfStudy { get; set; }
    public string? Grade { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsCompleted { get; set; }
    public string? Remarks { get; set; }
}

public sealed class EmployeeAcademicRecordRequest : OrganizationScopedRequest
{
    public string? Examination { get; set; }
    public string? BoardOrUniversity { get; set; }
    public string? Institution { get; set; }
    public int? PassingYear { get; set; }
    public string? RollNumber { get; set; }
    public string? GradeOrPercentage { get; set; }
    public string? Subjects { get; set; }
    public string? Remarks { get; set; }
}

public sealed class EmployeeEmploymentRecordRequest : OrganizationScopedRequest
{
    public string? CompanyName { get; set; }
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

public sealed class EmployeeParentRequest : OrganizationScopedRequest
{
    public string? Relationship { get; set; }
    public string? Name { get; set; }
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

public sealed class EmployeeJobResponsibilityRequest : OrganizationScopedRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Kpi { get; set; }
    public string? Priority { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsCurrent { get; set; }
    public string? Remarks { get; set; }
}

public sealed class EmployeeSalaryDetailRequest : OrganizationScopedRequest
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
    public string? Currency { get; set; }
    public string? PayFrequency { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Notes { get; set; }
}

public sealed class EmployeeChildRequest : OrganizationScopedRequest
{
    public string? Name { get; set; }
    public string? Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? SchoolOrOccupation { get; set; }
    public string? NationalId { get; set; }
    public bool IsDependent { get; set; }
    public string? Remarks { get; set; }
}

public sealed class EmployeeEmergencyContactRequest : OrganizationScopedRequest
{
    public string? Name { get; set; }
    public string? Relationship { get; set; }
    public string? Phone { get; set; }
    public string? AlternatePhone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public bool IsPrimary { get; set; }
    public string? Remarks { get; set; }
}
