using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class LeaveMappings
{
    public static LeaveTypeDto ToDto(this LeaveType entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.Description,
            entity.AnnualEntitlementDays,
            entity.IsPaid,
            entity.RequiresDocument,
            entity.AllowsHalfDay,
            entity.IsActive,
            entity.CreationTime,
            entity.LastModificationTime,
            entity.BranchId,
            entity.DepartmentId,
            entity.SectionId);

    public static void Apply(this LeaveType entity, LeaveTypeRequest request)
    {
        entity.ApplyOrganizationScope(request, allowAll: true);
        entity.Name = request.Name.Trim();
        entity.Code = string.IsNullOrWhiteSpace(request.Code) ? string.Empty : request.Code.Trim().ToUpperInvariant();
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        entity.AnnualEntitlementDays = request.AnnualEntitlementDays;
        entity.IsPaid = request.IsPaid;
        entity.RequiresDocument = request.RequiresDocument;
        entity.AllowsHalfDay = request.AllowsHalfDay;
        entity.IsActive = request.IsActive;
    }

    public static LeavePolicyDto ToDto(this LeavePolicy entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.LeaveTypeId,
            entity.LeaveType?.Name ?? string.Empty,
            entity.EffectiveFrom,
            entity.AnnualEntitlementDays,
            entity.MaxConsecutiveDays,
            entity.AllowsHalfDay,
            entity.RequiresDocument,
            entity.ApprovalLevels,
            entity.CarryForwardEnabled,
            entity.MaxCarryForwardDays,
            entity.CarryForwardExpiryMonths,
            entity.EncashmentEnabled,
            entity.MaxEncashmentDays,
            entity.MinimumBalanceAfterEncashment,
            entity.IsDefault,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime,
            entity.BranchId,
            entity.DepartmentId,
            entity.SectionId);

    public static void Apply(this LeavePolicy entity, LeavePolicyRequest request)
    {
        entity.ApplyOrganizationScope(request, allowAll: true);
        entity.Name = request.Name.Trim();
        entity.Code = string.IsNullOrWhiteSpace(request.Code) ? string.Empty : request.Code.Trim().ToUpperInvariant();
        entity.LeaveTypeId = request.LeaveTypeId;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.AnnualEntitlementDays = request.AnnualEntitlementDays;
        entity.MaxConsecutiveDays = request.MaxConsecutiveDays;
        entity.AllowsHalfDay = request.AllowsHalfDay;
        entity.RequiresDocument = request.RequiresDocument;
        entity.ApprovalLevels = request.ApprovalLevels;
        entity.CarryForwardEnabled = request.CarryForwardEnabled;
        entity.MaxCarryForwardDays = request.CarryForwardEnabled ? request.MaxCarryForwardDays : 0m;
        entity.CarryForwardExpiryMonths = request.CarryForwardEnabled ? request.CarryForwardExpiryMonths : 0;
        entity.EncashmentEnabled = request.EncashmentEnabled;
        entity.MaxEncashmentDays = request.EncashmentEnabled ? request.MaxEncashmentDays : 0m;
        entity.MinimumBalanceAfterEncashment = request.EncashmentEnabled ? request.MinimumBalanceAfterEncashment : 0m;
        entity.IsDefault = request.IsDefault;
        entity.IsActive = request.IsActive;
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
    }

    public static LeaveEntitlementDto ToDto(this LeaveEntitlement entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeName(entity.Employee),
            entity.LeaveTypeId,
            entity.LeaveType?.Name ?? string.Empty,
            entity.LeaveYear,
            entity.EntitledDays,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime,
            entity.BranchId,
            entity.DepartmentId,
            entity.SectionId);

    public static LeaveOpeningBalanceDto ToDto(this LeaveOpeningBalance entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.LeaveTypeId,
            entity.LeaveType?.Name ?? string.Empty,
            entity.LeaveYear,
            entity.OpeningDays,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static LeaveApplicationDto ToDto(this LeaveApplication entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.Employee?.Branch?.Name,
            entity.LeaveTypeId,
            entity.LeaveType?.Name ?? string.Empty,
            entity.LeavePolicyId,
            entity.LeavePolicy?.Name,
            entity.FromDate,
            entity.ToDate,
            entity.IsHalfDay,
            entity.HalfDaySession,
            entity.TotalDays,
            entity.Reason,
            entity.SupportingDocumentName,
            entity.SupportingDocumentPath,
            entity.Status,
            entity.CurrentApprovalLevel,
            entity.RequiredApprovalLevels,
            entity.ApprovedBy,
            entity.ApprovedAt,
            entity.ApproverRemarks,
            entity.Approvals
                .OrderBy(x => x.Level)
                .ThenBy(x => x.DecidedAt)
                .Select(x => new LeaveApprovalDto(x.Id, x.Level, x.ApproverUserId, x.Decision, x.Remarks, x.DecidedAt))
                .ToList(),
            entity.CreationTime,
            entity.LastModificationTime);

    public static LeaveAdjustmentDto ToDto(this LeaveAdjustment entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.LeaveTypeId,
            entity.LeaveType?.Name ?? string.Empty,
            entity.LeaveYear,
            entity.AdjustmentDays,
            entity.PreviousBalance,
            entity.NewBalance,
            entity.Reason,
            entity.CreationTime);

    internal static string EmployeeName(Employee? employee) =>
        employee is null
            ? string.Empty
            : string.Join(
                " ",
                new[] { employee.FirstName, employee.MiddleName, employee.LastName }
                    .Where(part => !string.IsNullOrWhiteSpace(part)));

    public static LeaveCarryForwardRuleDto ToDto(this LeaveCarryForwardRule entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.LeaveTypeId,
            entity.LeaveType?.Name ?? string.Empty,
            entity.MaxCarryForwardDays,
            entity.ExpiryMonths,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime,
            entity.BranchId,
            entity.DepartmentId,
            entity.SectionId);

    public static void Apply(this LeaveCarryForwardRule entity, LeaveCarryForwardRuleRequest request)
    {
        entity.ApplyOrganizationScope(request, allowAll: true);
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.LeaveTypeId = request.LeaveTypeId;
        entity.MaxCarryForwardDays = request.MaxCarryForwardDays;
        entity.ExpiryMonths = request.ExpiryMonths;
        entity.IsActive = request.IsActive;
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
    }

    public static LeaveEncashmentRuleDto ToDto(this LeaveEncashmentRule entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.LeaveTypeId,
            entity.LeaveType?.Name ?? string.Empty,
            entity.MaxEncashmentDays,
            entity.MinimumBalanceAfterEncashment,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime,
            entity.BranchId,
            entity.DepartmentId,
            entity.SectionId);

    public static void Apply(this LeaveEncashmentRule entity, LeaveEncashmentRuleRequest request)
    {
        entity.ApplyOrganizationScope(request, allowAll: true);
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.LeaveTypeId = request.LeaveTypeId;
        entity.MaxEncashmentDays = request.MaxEncashmentDays;
        entity.MinimumBalanceAfterEncashment = request.MinimumBalanceAfterEncashment;
        entity.IsActive = request.IsActive;
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
    }

    public static LeaveYearSettingDto ToDto(this LeaveYearSetting entity) =>
        new(
            entity.Id,
            entity.Year,
            entity.Name,
            entity.StartDate,
            entity.EndDate,
            entity.IsCurrent,
            entity.IsClosed,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this LeaveYearSetting entity, LeaveYearSettingRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.Year = request.Year;
        entity.Name = request.Name.Trim();
        entity.StartDate = request.StartDate.Date;
        entity.EndDate = request.EndDate.Date;
        entity.IsCurrent = request.IsCurrent;
        entity.IsClosed = request.IsClosed;
        entity.IsActive = request.IsActive;
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
    }

    public static LeaveDayTypeDto ToDto(this LeaveDayType entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.IsHalfDay,
            entity.Session,
            entity.DayValue,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this LeaveDayType entity, LeaveDayTypeRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.IsHalfDay = request.IsHalfDay;
        entity.Session = request.IsHalfDay
            ? LeaveHalfDaySessionValues.CanonicalOr(request.Session, LeaveHalfDaySessionValues.FirstHalf)
            : null;
        entity.DayValue = request.DayValue;
        entity.IsActive = request.IsActive;
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
    }

    public static LeaveReasonDto ToDto(this LeaveReason entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.RequiresDetails,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this LeaveReason entity, LeaveReasonRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.RequiresDetails = request.RequiresDetails;
        entity.IsActive = request.IsActive;
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
    }

    public static LeaveSupportingDocumentDto ToDto(this LeaveSupportingDocument entity) =>
        new(
            entity.Id,
            entity.LeaveApplicationId,
            entity.LeaveApplication?.Employee?.EmployeeNo ?? string.Empty,
            EmployeeName(entity.LeaveApplication?.Employee),
            entity.LeaveApplication?.LeaveType?.Name ?? string.Empty,
            entity.DocumentName,
            entity.DocumentPath,
            entity.FileSizeBytes,
            entity.Notes,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this LeaveSupportingDocument entity, LeaveSupportingDocumentRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.LeaveApplicationId = request.LeaveApplicationId is { } applicationId && applicationId != Guid.Empty
            ? applicationId
            : null;
        entity.DocumentName = request.DocumentName.Trim();
        entity.DocumentPath = request.DocumentPath.Trim();
        entity.FileSizeBytes = request.FileSizeBytes;
        entity.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
    }

    public static LeaveApprovalLevelDto ToDto(this LeaveApprovalLevel entity) =>
        new(
            entity.Id,
            entity.LeavePolicyId,
            entity.LeavePolicy?.Name ?? string.Empty,
            entity.LeavePolicy?.LeaveTypeId ?? Guid.Empty,
            entity.LeavePolicy?.LeaveType?.Name ?? string.Empty,
            entity.LevelNumber,
            entity.ApproverRole,
            entity.IsMandatory,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this LeaveApprovalLevel entity, LeaveApprovalLevelRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.LeavePolicyId = request.LeavePolicyId;
        entity.LevelNumber = request.LevelNumber;
        entity.ApproverRole = request.ApproverRole.Trim();
        entity.IsMandatory = request.IsMandatory;
        entity.IsActive = request.IsActive;
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
    }

    public static LeaveBalanceAdjustmentDto ToDto(this LeaveBalanceAdjustment entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.LeaveTypeId,
            entity.LeaveType?.Name ?? string.Empty,
            entity.LeaveYear,
            entity.AdjustmentType,
            entity.Days,
            entity.PreviousBalance,
            entity.NewBalance,
            entity.Reason,
            entity.AdjustmentDate,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this LeaveBalanceAdjustment entity, LeaveBalanceAdjustmentRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.EmployeeId = request.EmployeeId;
        entity.LeaveTypeId = request.LeaveTypeId;
        entity.LeaveYear = request.LeaveYear;
        entity.AdjustmentType = LeaveAdjustmentTypeValues.TryCanonicalize(request.AdjustmentType, out var type)
            ? type
            : LeaveAdjustmentTypeValues.Add;
        entity.Days = request.Days;
        entity.Reason = request.Reason.Trim();
        entity.AdjustmentDate = request.AdjustmentDate.Date;
    }

    public static LeaveManualCorrectionDto ToDto(this LeaveManualCorrection entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.LeaveTypeId,
            entity.LeaveType?.Name ?? string.Empty,
            entity.LeaveYear,
            entity.PreviousBalance,
            entity.CorrectedBalance,
            entity.AdjustmentDays,
            entity.Reason,
            entity.CorrectionDate,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this LeaveManualCorrection entity, LeaveManualCorrectionRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.EmployeeId = request.EmployeeId;
        entity.LeaveTypeId = request.LeaveTypeId;
        entity.LeaveYear = request.LeaveYear;
        entity.Reason = request.Reason.Trim();
        entity.CorrectionDate = request.CorrectionDate.Date;
    }

    public static LeaveAdjustmentReasonDto ToDto(this LeaveAdjustmentReason entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.AdjustmentType,
            entity.RequiresDetails,
            entity.IsActive,
            entity.Description,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this LeaveAdjustmentReason entity, LeaveAdjustmentReasonRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.AdjustmentType = LeaveAdjustmentTypeValues.TryCanonicalize(request.AdjustmentType, out var type)
            ? type
            : LeaveAdjustmentTypeValues.Both;
        entity.RequiresDetails = request.RequiresDetails;
        entity.IsActive = request.IsActive;
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
    }
}

internal static class LeaveRequestGuards
{
    public static int RequireYear(int year)
    {
        if (year < 2000 || year > 2100)
        {
            throw new ValidationAppException("Select a valid leave year.");
        }

        return year;
    }
}
