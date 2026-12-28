namespace MultiTERP.Application.HRM.DTOs;

// ---------- 6.1 Insurance Policy Setup ----------

public sealed record InsurancePolicySetupDto(
    Guid Id,
    string Name,
    string Code,
    string PolicyType,
    string ProviderName,
    decimal CoverageAmount,
    decimal AnnualPremium,
    decimal EmployeeContribution,
    decimal EmployerContribution,
    decimal ClaimLimit,
    int EligibilityMonths,
    DateTime EffectiveFrom,
    DateTime? EffectiveTo,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class InsurancePolicySetupRequest : OrganizationScopedRequest
{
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

// ---------- 6.2 Employee Insurance Enrollment ----------

public sealed record EmployeeInsuranceEnrollmentDto(
    Guid Id,
    string EnrollmentNo,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    Guid? InsurancePolicySetupId,
    string? PolicyName,
    string? PolicyCode,
    string? PolicyType,
    DateTime EnrollmentDate,
    DateTime EffectiveFrom,
    DateTime? EffectiveTo,
    decimal CoverageAmount,
    decimal EmployeeContribution,
    decimal EmployerContribution,
    string? NomineeName,
    string? NomineeRelation,
    string Status,
    DateTime? ApprovedAt,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeeInsuranceEnrollmentRequest : OrganizationScopedRequest
{
    public string? EnrollmentNo { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid? InsurancePolicySetupId { get; set; }
    public DateTime EnrollmentDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public decimal CoverageAmount { get; set; }
    public decimal EmployeeContribution { get; set; }
    public decimal EmployerContribution { get; set; }
    public string? NomineeName { get; set; }
    public string? NomineeRelation { get; set; }
    public string? Remarks { get; set; }
}

// ---------- 6.3 Insurance Claim ----------

public sealed record InsuranceClaimDto(
    Guid Id,
    string ClaimNo,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    Guid? EmployeeInsuranceEnrollmentId,
    string? EnrollmentNo,
    Guid? InsurancePolicySetupId,
    string? PolicyName,
    DateTime ClaimDate,
    DateTime IncidentDate,
    string ClaimType,
    string ProviderName,
    string Diagnosis,
    decimal ClaimAmount,
    decimal ApprovedAmount,
    string Status,
    DateTime? ApprovedAt,
    string? ApprovalRemarks,
    DateTime? SettledAt,
    string? SettlementReference,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class InsuranceClaimRequest : OrganizationScopedRequest
{
    public string? ClaimNo { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid? EmployeeInsuranceEnrollmentId { get; set; }
    public Guid? InsurancePolicySetupId { get; set; }
    public DateTime ClaimDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime IncidentDate { get; set; } = DateTime.UtcNow.Date;
    public string ClaimType { get; set; } = "Hospitalization";
    public string ProviderName { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public decimal ClaimAmount { get; set; }
    public string? Remarks { get; set; }
}

public sealed class InsuranceClaimDecisionRequest : OrganizationScopedRequest
{
    public decimal ApprovedAmount { get; set; }
    public string? Remarks { get; set; }
}

public sealed class InsuranceClaimSettlementRequest : OrganizationScopedRequest
{
    public string ReferenceNo { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

// ---------- 7.1 Medical Benefit Setup ----------

public sealed record MedicalBenefitSetupDto(
    Guid Id,
    string Name,
    string Code,
    string BenefitType,
    decimal AnnualLimit,
    decimal PerVisitLimit,
    decimal CoveragePercent,
    int EligibilityMonths,
    DateTime EffectiveFrom,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class MedicalBenefitSetupRequest : OrganizationScopedRequest
{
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

// ---------- 7.2 Medical Claim Entry / 7.3 Medical Claim Approval ----------

public sealed record MedicalClaimEntryDto(
    Guid Id,
    string ClaimNo,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    Guid? MedicalBenefitSetupId,
    string? BenefitName,
    DateTime ClaimDate,
    DateTime TreatmentDate,
    string ClaimType,
    string ProviderName,
    string Diagnosis,
    string? PatientName,
    decimal ClaimAmount,
    decimal ApprovedAmount,
    string Status,
    DateTime? ApprovedAt,
    string? ApprovalRemarks,
    DateTime? PaidAt,
    string? PaymentReference,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class MedicalClaimEntryRequest : OrganizationScopedRequest
{
    public string? ClaimNo { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid? MedicalBenefitSetupId { get; set; }
    public DateTime ClaimDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime TreatmentDate { get; set; } = DateTime.UtcNow.Date;
    public string ClaimType { get; set; } = "Outpatient";
    public string ProviderName { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string? PatientName { get; set; }
    public decimal ClaimAmount { get; set; }
    public string? Remarks { get; set; }
}

public sealed class MedicalClaimDecisionRequest : OrganizationScopedRequest
{
    public decimal ApprovedAmount { get; set; }
    public string? Remarks { get; set; }
}

public sealed class MedicalClaimPaymentRequest : OrganizationScopedRequest
{
    public string PaymentReference { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

// ---------- 8.1 Welfare Fund Setup ----------

public sealed record WelfareFundSetupDto(
    Guid Id,
    string Name,
    string Code,
    string FundType,
    decimal MonthlyEmployeeContribution,
    decimal MonthlyEmployerContribution,
    decimal OpeningBalance,
    decimal MaximumAssistanceAmount,
    int EligibilityMonths,
    DateTime EffectiveFrom,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class WelfareFundSetupRequest : OrganizationScopedRequest
{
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

// ---------- 8.2 Employee Welfare Request / 8.3 Welfare Assistance Approval ----------

public sealed record EmployeeWelfareRequestDto(
    Guid Id,
    string RequestNo,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    Guid? WelfareFundSetupId,
    string? FundName,
    string AssistanceType,
    DateTime RequestDate,
    DateTime? RequiredDate,
    decimal RequestedAmount,
    decimal ApprovedAmount,
    string Reason,
    string Status,
    DateTime? ApprovedAt,
    string? ApprovalRemarks,
    DateTime? DisbursedAt,
    string? PaymentMethod,
    string? PaymentReference,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeeWelfareRequestInput : OrganizationScopedRequest
{
    public string? RequestNo { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid? WelfareFundSetupId { get; set; }
    public string AssistanceType { get; set; } = "Medical Assistance";
    public DateTime RequestDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? RequiredDate { get; set; }
    public decimal RequestedAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

public sealed class WelfareRequestDecisionRequest : OrganizationScopedRequest
{
    public decimal ApprovedAmount { get; set; }
    public string? Remarks { get; set; }
}

public sealed class WelfareRequestDisbursementRequest : OrganizationScopedRequest
{
    public string PaymentMethod { get; set; } = "Bank Transfer";
    public string ReferenceNo { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

// ---------- 9. Benefits & Welfare Report rows ----------

public sealed record EmployeeBenefitSummaryDto(
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    int BenefitCount,
    int ActiveBenefitCount,
    string BenefitTypes,
    decimal EmployerContribution,
    decimal EmployeeContribution,
    decimal CoverageAmount);

public sealed record InsuranceReportRowDto(
    Guid EnrollmentId,
    string EnrollmentNo,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    Guid? InsurancePolicySetupId,
    string? PolicyName,
    string? PolicyCode,
    string? PolicyType,
    string? ProviderName,
    DateTime EnrollmentDate,
    DateTime EffectiveFrom,
    DateTime? EffectiveTo,
    decimal CoverageAmount,
    decimal EmployeeContribution,
    decimal EmployerContribution,
    string Status,
    int ClaimCount,
    decimal ClaimAmount,
    decimal ApprovedAmount,
    decimal SettledAmount);
