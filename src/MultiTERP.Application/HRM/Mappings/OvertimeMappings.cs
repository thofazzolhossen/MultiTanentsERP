using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class OvertimeMappings
{
    public static OvertimeRequestDto ToDto(this OvertimeRequest entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.OvertimeDate,
            entity.OvertimeType,
            entity.StartTime,
            entity.EndTime,
            entity.RequestedMinutes,
            entity.Reason,
            entity.Status,
            entity.ApprovedBy,
            entity.ApprovedAt,
            entity.ApproverRemarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this OvertimeRequest entity, OvertimeRequestRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.EmployeeId = request.EmployeeId;
        entity.OvertimeDate = request.OvertimeDate.Date;
        entity.OvertimeType = OvertimeTypeValues.CanonicalOr(request.OvertimeType, OvertimeTypeValues.Weekday);
        entity.StartTime = request.StartTime;
        entity.EndTime = request.EndTime;
        entity.RequestedMinutes = request.RequestedMinutes;
        entity.Reason = request.Reason.Trim();
    }

    public static OvertimeEntryDto ToDto(this OvertimeEntry entity)
    {
        var hours = Math.Round(entity.PayableMinutes / 60m, 2);
        return new OvertimeEntryDto(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.OvertimeDate,
            entity.OvertimeType,
            entity.Minutes,
            entity.Source,
            entity.RequestId,
            entity.Remarks,
            entity.PolicyId,
            entity.Policy?.Name,
            entity.IsCalculated,
            entity.PayableMinutes,
            hours,
            entity.RateMultiplier,
            entity.CalculatedAt,
            entity.CreationTime,
            entity.LastModificationTime);
    }

    public static void Apply(this OvertimeEntry entity, OvertimeEntryRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.EmployeeId = request.EmployeeId;
        entity.OvertimeDate = request.OvertimeDate.Date;
        entity.OvertimeType = OvertimeTypeValues.CanonicalOr(request.OvertimeType, OvertimeTypeValues.Weekday);
        entity.Minutes = request.Minutes;
        entity.Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();
        ResetCalculation(entity);
    }

    public static void ResetCalculation(this OvertimeEntry entity)
    {
        entity.PolicyId = null;
        entity.Policy = null;
        entity.IsCalculated = false;
        entity.PayableMinutes = 0;
        entity.RateMultiplier = 1m;
        entity.CalculatedAt = null;
    }

    public static OvertimeAdjustmentDto ToDto(this OvertimeAdjustment entity) =>
        new(
            entity.Id,
            entity.OvertimeEntryId,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeName(entity.Employee),
            entity.OvertimeDate,
            entity.OvertimeEntry?.OvertimeType ?? OvertimeTypeValues.Weekday,
            entity.AdjustmentMinutes,
            entity.PreviousMinutes,
            entity.NewMinutes,
            entity.Reason,
            entity.CreationTime);

    public static OvertimeAdjustmentEntryOptionDto ToOptionDto(this OvertimeEntry entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeName(entity.Employee),
            entity.OvertimeDate,
            entity.OvertimeType,
            entity.Minutes);

    private static string EmployeeName(Employee? employee) =>
        employee is null
            ? string.Empty
            : string.Join(
                " ",
                new[] { employee.FirstName, employee.MiddleName, employee.LastName }
                    .Where(part => !string.IsNullOrWhiteSpace(part)));
}
