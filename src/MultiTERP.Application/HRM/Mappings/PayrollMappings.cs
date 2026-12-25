using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class PayrollMappings
{
    public static SalaryComponentDto ToDto(this SalaryComponent entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.ComponentType,
            entity.CalculationType,
            entity.DefaultAmount,
            entity.Percentage,
            entity.PercentageBase,
            entity.IsTaxable,
            entity.IsStatutory,
            entity.IncludeInGross,
            entity.DisplayOrder,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static SalaryStructureDto ToDto(this SalaryStructure entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.BranchId,
            entity.Branch?.Name,
            entity.EffectiveFrom,
            entity.PayFrequency,
            entity.Currency,
            entity.IsDefault,
            entity.IsActive,
            entity.Description,
            entity.Items
                .OrderBy(x => x.DisplayOrder)
                .ThenBy(x => x.SalaryComponent?.Name)
                .Select(item => new SalaryStructureItemDto(
                    item.Id,
                    item.SalaryComponentId,
                    item.SalaryComponent?.Name ?? string.Empty,
                    item.SalaryComponent?.Code ?? string.Empty,
                    item.SalaryComponent?.ComponentType ?? "Earning",
                    item.CalculationType,
                    item.Amount,
                    item.Percentage,
                    item.PercentageBase,
                    item.DisplayOrder))
                .ToList(),
            entity.CreationTime,
            entity.LastModificationTime);

    public static EmployeeSalaryAssignmentDto ToDto(this EmployeeSalaryAssignment entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.SalaryStructureId,
            entity.SalaryStructure?.Name,
            entity.EffectiveFrom,
            entity.BasicSalary,
            entity.GrossSalary,
            entity.TotalDeductions,
            entity.NetSalary,
            entity.Currency,
            entity.PayFrequency,
            entity.PaymentMethod,
            entity.Status,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static PayrollPolicyRuleDto ToDto(this PayrollPolicyRule entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.BranchId,
            entity.Branch?.Name,
            entity.EffectiveFrom,
            entity.WorkingDaysPerMonth,
            entity.WorkingHoursPerDay,
            entity.AttendanceIntegrationEnabled,
            entity.AbsentDeductionEnabled,
            entity.LateGraceMinutes,
            entity.AllowedLateCount,
            entity.LateDeductionEnabled,
            entity.LateDeductionAmount,
            entity.OvertimeEnabled,
            entity.OvertimeRateMultiplier,
            entity.BonusIncluded,
            entity.TaxEnabled,
            entity.TaxPercentage,
            entity.ProvidentFundEnabled,
            entity.ProvidentFundEmployeePercent,
            entity.ProvidentFundEmployerPercent,
            entity.RoundOffMode,
            entity.IsDefault,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static SalaryIncrementAdjustmentDto ToDto(this SalaryIncrementAdjustment entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.EffectiveDate,
            entity.AdjustmentType,
            entity.PreviousBasicSalary,
            entity.NewBasicSalary,
            entity.IncrementAmount,
            entity.IncrementPercent,
            entity.Reason,
            entity.Status,
            entity.AppliedAt,
            entity.CreationTime,
            entity.LastModificationTime);

    public static BonusIncentiveEntryDto ToDto(this BonusIncentiveEntry entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.EntryType,
            entity.Title,
            entity.PayYear,
            entity.PayMonth,
            entity.Amount,
            entity.IsTaxable,
            entity.Status,
            entity.ApprovedAt,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static PayrollDeductionAdjustmentDto ToDto(this PayrollDeductionAdjustment entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.DeductionType,
            entity.Description,
            entity.PayYear,
            entity.PayMonth,
            entity.Amount,
            entity.RecoveryMode,
            entity.Status,
            entity.ApprovedAt,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static PayrollInputDto ToDto(this PayrollInput entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            PayrollText.EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.PayYear,
            entity.PayMonth,
            entity.WorkingDays,
            entity.PresentDays,
            entity.PaidLeaveDays,
            entity.AbsentDays,
            entity.OvertimeHours,
            entity.LateCount,
            entity.Source,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static PayrollRunDto ToDto(this PayrollRun entity) =>
        new(
            entity.Id,
            entity.RunNo,
            entity.Title,
            entity.PayYear,
            entity.PayMonth,
            entity.PayDate,
            entity.BranchId,
            entity.Branch?.Name,
            entity.PayFrequency,
            entity.Status,
            entity.EmployeeCount,
            entity.GrossTotal,
            entity.DeductionTotal,
            entity.NetTotal,
            entity.EmployerCost,
            entity.Notes,
            entity.ProcessedBy,
            entity.ProcessedAt,
            entity.ReviewedBy,
            entity.ReviewedAt,
            entity.ReviewRemarks,
            entity.ApprovedBy,
            entity.ApprovedAt,
            entity.ApprovalRemarks,
            entity.PaymentMethod,
            entity.PaymentReference,
            entity.DisbursedBy,
            entity.DisbursedAt,
            entity.CreationTime,
            entity.LastModificationTime);

    public static PayrollRunLineDto ToDto(this PayrollRunLine entity)
    {
        var run = entity.PayrollRun;
        return new PayrollRunLineDto(
            entity.Id,
            entity.PayrollRunId,
            run?.RunNo ?? string.Empty,
            run?.Title ?? string.Empty,
            run?.PayYear ?? 0,
            run?.PayMonth ?? 0,
            run?.Status ?? string.Empty,
            entity.EmployeeId,
            entity.EmployeeNo,
            entity.EmployeeName,
            entity.DepartmentName,
            entity.BranchName,
            entity.DesignationName,
            entity.BasicSalary,
            entity.StructureGross,
            entity.TotalEarnings,
            entity.TotalDeductions,
            entity.NetPay,
            entity.WorkingDays,
            entity.PresentDays,
            entity.PaidLeaveDays,
            entity.AbsentDays,
            entity.OvertimeHours,
            entity.OvertimeAmount,
            entity.BonusAmount,
            entity.LopAmount,
            entity.OtherDeductionAmount,
            entity.TaxAmount,
            entity.ProvidentFundAmount,
            entity.EmployerPfAmount,
            entity.IsVerified,
            entity.VerifiedAt,
            entity.Remarks,
            PayrollJson.ReadBreakdown(entity.EarningBreakdownJson),
            PayrollJson.ReadBreakdown(entity.DeductionBreakdownJson));
    }
}
