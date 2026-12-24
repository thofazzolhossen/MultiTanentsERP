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
            entity.LastModificationTime);

    public static void Apply(this LeaveType entity, LeaveTypeRequest request)
    {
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
            entity.LastModificationTime);

    public static void Apply(this LeavePolicy entity, LeavePolicyRequest request)
    {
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
            entity.LastModificationTime);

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
