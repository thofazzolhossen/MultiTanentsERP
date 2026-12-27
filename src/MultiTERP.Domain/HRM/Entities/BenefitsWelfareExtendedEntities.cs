using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

/// <summary>Insurance policy/plan setup (health, life, accident) offered to employees.</summary>
public sealed partial class InsurancePolicySetup : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string PolicyType { get; set; } = "Health Insurance";
    public string ProviderName { get; set; } = string.Empty;
    public decimal CoverageAmount { get; set; }
    public decimal AnnualPremium { get; set; }
    public decimal EmployeeContribution { get; set; }
    public decimal EmployerContribution { get; set; }
    public decimal ClaimLimit { get; set; }
    public int EligibilityMonths { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Employee enrollment under an insurance policy.</summary>
public sealed partial class EmployeeInsuranceEnrollment : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string EnrollmentNo { get; set; } = string.Empty;
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? InsurancePolicySetupId { get; set; }
    public InsurancePolicySetup? InsurancePolicySetup { get; set; }

    public DateTime EnrollmentDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public decimal CoverageAmount { get; set; }
    public decimal EmployeeContribution { get; set; }
    public decimal EmployerContribution { get; set; }
    public string? NomineeName { get; set; }
    public string? NomineeRelation { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime? ApprovedAt { get; set; }
    public string? Remarks { get; set; }
}

/// <summary>Insurance claim raised by an employee against an enrollment/policy.</summary>
public sealed partial class InsuranceClaim : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string ClaimNo { get; set; } = string.Empty;
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? EmployeeInsuranceEnrollmentId { get; set; }
    public EmployeeInsuranceEnrollment? EmployeeInsuranceEnrollment { get; set; }
    public Guid? InsurancePolicySetupId { get; set; }
    public InsurancePolicySetup? InsurancePolicySetup { get; set; }

    public DateTime ClaimDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime IncidentDate { get; set; } = DateTime.UtcNow.Date;
    public string ClaimType { get; set; } = "Hospitalization";
    public string ProviderName { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public decimal ClaimAmount { get; set; }
    public decimal ApprovedAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime? ApprovedAt { get; set; }
    public Guid? ApprovedBy { get; set; }
    public string? ApprovalRemarks { get; set; }
    public DateTime? SettledAt { get; set; }
    public string? SettlementReference { get; set; }
    public string? Remarks { get; set; }
}

/// <summary>Medical benefit plan setup defining limits, coverage and eligibility.</summary>
public sealed partial class MedicalBenefitSetup : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string BenefitType { get; set; } = "Outpatient";
    public decimal AnnualLimit { get; set; }
    public decimal PerVisitLimit { get; set; }
    public decimal CoveragePercent { get; set; } = 100m;
    public int EligibilityMonths { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Medical expense claim entered by an employee and later approved/rejected.</summary>
public sealed partial class MedicalClaimEntry : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string ClaimNo { get; set; } = string.Empty;
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? MedicalBenefitSetupId { get; set; }
    public MedicalBenefitSetup? MedicalBenefitSetup { get; set; }

    public DateTime ClaimDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime TreatmentDate { get; set; } = DateTime.UtcNow.Date;
    public string ClaimType { get; set; } = "Outpatient";
    public string ProviderName { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string? PatientName { get; set; }
    public decimal ClaimAmount { get; set; }
    public decimal ApprovedAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime? ApprovedAt { get; set; }
    public Guid? ApprovedBy { get; set; }
    public string? ApprovalRemarks { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? PaymentReference { get; set; }
    public string? Remarks { get; set; }
}

/// <summary>Employee welfare fund setup defining contributions, limits and eligibility.</summary>
public sealed partial class WelfareFundSetup : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string FundType { get; set; } = "General Welfare";
    public decimal MonthlyEmployeeContribution { get; set; }
    public decimal MonthlyEmployerContribution { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal MaximumAssistanceAmount { get; set; }
    public int EligibilityMonths { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Welfare assistance request submitted by an employee against a welfare fund.</summary>
public sealed partial class EmployeeWelfareRequest : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string RequestNo { get; set; } = string.Empty;
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? WelfareFundSetupId { get; set; }
    public WelfareFundSetup? WelfareFundSetup { get; set; }

    public string AssistanceType { get; set; } = "Medical Assistance";
    public DateTime RequestDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? RequiredDate { get; set; }
    public decimal RequestedAmount { get; set; }
    public decimal ApprovedAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public DateTime? ApprovedAt { get; set; }
    public Guid? ApprovedBy { get; set; }
    public string? ApprovalRemarks { get; set; }
    public DateTime? DisbursedAt { get; set; }
    public Guid? DisbursedBy { get; set; }
    public string? PaymentMethod { get; set; }
    public string? PaymentReference { get; set; }
    public string? Remarks { get; set; }
}
