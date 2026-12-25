using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class BenefitsWelfareExtendedMappings
{
    public static InsurancePolicySetupDto ToDto(this InsurancePolicySetup entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.PolicyType,
            entity.ProviderName,
            entity.CoverageAmount,
            entity.AnnualPremium,
            entity.EmployeeContribution,
            entity.EmployerContribution,
            entity.ClaimLimit,
            entity.EligibilityMonths,
            entity.EffectiveFrom,
            entity.EffectiveTo,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static EmployeeInsuranceEnrollmentDto ToDto(this EmployeeInsuranceEnrollment entity) =>
        new(
            entity.Id,
            entity.EnrollmentNo,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.InsurancePolicySetupId,
            entity.InsurancePolicySetup?.Name,
            entity.InsurancePolicySetup?.Code,
            entity.InsurancePolicySetup?.PolicyType,
            entity.EnrollmentDate,
            entity.EffectiveFrom,
            entity.EffectiveTo,
            entity.CoverageAmount,
            entity.EmployeeContribution,
            entity.EmployerContribution,
            entity.NomineeName,
            entity.NomineeRelation,
            entity.Status,
            entity.ApprovedAt,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static InsuranceClaimDto ToDto(this InsuranceClaim entity) =>
        new(
            entity.Id,
            entity.ClaimNo,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.EmployeeInsuranceEnrollmentId,
            entity.EmployeeInsuranceEnrollment?.EnrollmentNo,
            entity.InsurancePolicySetupId,
            entity.InsurancePolicySetup?.Name,
            entity.ClaimDate,
            entity.IncidentDate,
            entity.ClaimType,
            entity.ProviderName,
            entity.Diagnosis,
            entity.ClaimAmount,
            entity.ApprovedAmount,
            entity.Status,
            entity.ApprovedAt,
            entity.ApprovalRemarks,
            entity.SettledAt,
            entity.SettlementReference,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static MedicalBenefitSetupDto ToDto(this MedicalBenefitSetup entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.BenefitType,
            entity.AnnualLimit,
            entity.PerVisitLimit,
            entity.CoveragePercent,
            entity.EligibilityMonths,
            entity.EffectiveFrom,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static MedicalClaimEntryDto ToDto(this MedicalClaimEntry entity) =>
        new(
            entity.Id,
            entity.ClaimNo,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.MedicalBenefitSetupId,
            entity.MedicalBenefitSetup?.Name,
            entity.ClaimDate,
            entity.TreatmentDate,
            entity.ClaimType,
            entity.ProviderName,
            entity.Diagnosis,
            entity.PatientName,
            entity.ClaimAmount,
            entity.ApprovedAmount,
            entity.Status,
            entity.ApprovedAt,
            entity.ApprovalRemarks,
            entity.PaidAt,
            entity.PaymentReference,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static WelfareFundSetupDto ToDto(this WelfareFundSetup entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.FundType,
            entity.MonthlyEmployeeContribution,
            entity.MonthlyEmployerContribution,
            entity.OpeningBalance,
            entity.MaximumAssistanceAmount,
            entity.EligibilityMonths,
            entity.EffectiveFrom,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static EmployeeWelfareRequestDto ToDto(this EmployeeWelfareRequest entity) =>
        new(
            entity.Id,
            entity.RequestNo,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.WelfareFundSetupId,
            entity.WelfareFundSetup?.Name,
            entity.AssistanceType,
            entity.RequestDate,
            entity.RequiredDate,
            entity.RequestedAmount,
            entity.ApprovedAmount,
            entity.Reason,
            entity.Status,
            entity.ApprovedAt,
            entity.ApprovalRemarks,
            entity.DisbursedAt,
            entity.PaymentMethod,
            entity.PaymentReference,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);
}
