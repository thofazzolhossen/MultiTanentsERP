using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class BenefitsWelfareMappings
{
    public static EmployeeBenefitAssignmentDto ToDto(this EmployeeBenefitAssignment entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.BenefitName,
            entity.BenefitCode,
            entity.BenefitType,
            entity.EnrollmentDate,
            entity.EffectiveFrom,
            entity.EffectiveTo,
            entity.EmployerContribution,
            entity.EmployeeContribution,
            entity.CoverageAmount,
            entity.Status,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static BonusSetupDto ToDto(this BonusSetup entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.BonusType,
            entity.CalculationType,
            entity.Amount,
            entity.Percentage,
            entity.PercentageBase,
            entity.EligibilityMonths,
            entity.IsTaxable,
            entity.EffectiveFrom,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static FestivalBonusEntryDto ToDto(this FestivalBonusEntry entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.BonusSetupId,
            entity.BonusSetup?.Name,
            entity.FestivalName,
            entity.BonusYear,
            entity.BasicSalary,
            entity.BonusAmount,
            entity.Status,
            entity.PaymentDate,
            entity.ApprovedAt,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static ProvidentFundSetupDto ToDto(this ProvidentFundSetup entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.EmployeeContributionPercent,
            entity.EmployerContributionPercent,
            entity.ContributionBase,
            entity.InterestRatePercent,
            entity.EligibilityMonths,
            entity.EffectiveFrom,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static EmployeePfContributionDto ToDto(this EmployeePfContribution entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.ProvidentFundSetupId,
            entity.ProvidentFundSetup?.Name,
            entity.PayYear,
            entity.PayMonth,
            entity.BasicSalary,
            entity.EmployeeContribution,
            entity.EmployerContribution,
            entity.InterestAmount,
            entity.TotalContribution,
            entity.Status,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static GratuityPolicySetupDto ToDto(this GratuityPolicySetup entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.GratuityDaysPerYear,
            entity.WorkingDaysPerMonth,
            entity.EligibilityYears,
            entity.MaximumAmount,
            entity.CalculationBase,
            entity.EffectiveFrom,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static GratuityCalculationDto ToDto(this GratuityCalculation entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.GratuityPolicySetupId,
            entity.GratuityPolicySetup?.Name,
            entity.JoinDate,
            entity.CalculationDate,
            entity.YearsOfService,
            entity.LastBasicSalary,
            entity.GratuityAmount,
            entity.Status,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static GratuitySettlementDto ToDto(this GratuitySettlement entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.GratuityCalculationId,
            entity.GratuityCalculation?.GratuityAmount,
            entity.SettlementDate,
            entity.SettledAmount,
            entity.PaymentMethod,
            entity.ReferenceNo,
            entity.Status,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static EmployeeLoanApplicationDto ToDto(this EmployeeLoanApplication entity) =>
        new(
            entity.Id,
            entity.LoanNo,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.LoanType,
            entity.LoanAmount,
            entity.InstallmentCount,
            entity.MonthlyInstallment,
            entity.InterestRatePercent,
            entity.Purpose,
            entity.ApplicationDate,
            entity.Status,
            entity.ApprovedAt,
            entity.ApprovalRemarks,
            entity.DisbursedAt,
            entity.PaymentMethod,
            entity.DisbursementReference,
            entity.TotalRecovered,
            entity.OutstandingAmount,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static EmployeeLoanRecoveryDto ToDto(this EmployeeLoanRecovery entity) =>
        new(
            entity.Id,
            entity.EmployeeLoanApplicationId,
            entity.LoanApplication?.LoanNo ?? string.Empty,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.InstallmentNo,
            entity.RecoveryDate,
            entity.Amount,
            entity.Mode,
            entity.Status,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);
}
