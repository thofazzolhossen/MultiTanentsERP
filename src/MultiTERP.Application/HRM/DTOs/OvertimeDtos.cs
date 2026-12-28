using MultiTERP.Domain.Common;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.DTOs;

public static class OvertimeTypeValues
{
    public const string Weekday = "Weekday";
    public const string Weekend = "Weekend";
    public const string Holiday = "Holiday";

    public static readonly string[] All = [Weekday, Weekend, Holiday];

    public static bool TryCanonicalize(string? value, out string canonical)
    {
        canonical = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var key = value.Trim().Replace("-", string.Empty).Replace("_", string.Empty).Replace(" ", string.Empty);
        foreach (var type in All)
        {
            if (string.Equals(type, key, StringComparison.OrdinalIgnoreCase))
            {
                canonical = type;
                return true;
            }
        }

        return false;
    }

    public static string CanonicalOr(string? value, string fallback) =>
        TryCanonicalize(value, out var canonical) ? canonical : fallback;
}

public sealed record OvertimeRequestDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    DateTime OvertimeDate,
    string OvertimeType,
    DateTime? StartTime,
    DateTime? EndTime,
    int RequestedMinutes,
    string Reason,
    string Status,
    Guid? ApprovedBy,
    DateTime? ApprovedAt,
    string? ApproverRemarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class OvertimeRequestRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public DateTime OvertimeDate { get; set; } = DateTime.UtcNow.Date;
    public string OvertimeType { get; set; } = OvertimeTypeValues.Weekday;
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int RequestedMinutes { get; set; } = 60;
    public string Reason { get; set; } = string.Empty;
}

public sealed record OvertimeEntryDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    DateTime OvertimeDate,
    string OvertimeType,
    int Minutes,
    string Source,
    Guid? RequestId,
    string? Remarks,
    Guid? PolicyId,
    string? PolicyName,
    bool IsCalculated,
    int PayableMinutes,
    decimal PayableHours,
    decimal RateMultiplier,
    DateTime? CalculatedAt,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class OvertimeEntryRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public DateTime OvertimeDate { get; set; } = DateTime.UtcNow.Date;
    public string OvertimeType { get; set; } = OvertimeTypeValues.Weekday;
    public int Minutes { get; set; } = 60;
    public string? Remarks { get; set; }
}

public sealed class OvertimeCalculationRequest : OrganizationScopedRequest
{
    public DateTime FromDate { get; set; } = DateTime.UtcNow.Date.AddDays(-30);
    public DateTime ToDate { get; set; } = DateTime.UtcNow.Date;
    public Guid? EmployeeId { get; set; }
}

public sealed record OvertimeCalculationResultDto(
    int EntriesProcessed,
    int EntriesUpdated,
    int TotalMinutes,
    int TotalPayableMinutes,
    decimal TotalPayableHours,
    string Message);

public sealed record OvertimeSummaryDto(
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    int EntryCount,
    int TotalMinutes,
    int TotalAdjustmentMinutes,
    int TotalPayableMinutes,
    decimal TotalPayableHours,
    int UncalculatedCount,
    DateTime? LastOvertimeDate);

public sealed record OvertimeAdjustmentDto(
    Guid Id,
    Guid OvertimeEntryId,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    DateTime OvertimeDate,
    string OvertimeType,
    int AdjustmentMinutes,
    int PreviousMinutes,
    int NewMinutes,
    string Reason,
    DateTime CreationTime);

public sealed record OvertimeAdjustmentEntryOptionDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    DateTime OvertimeDate,
    string OvertimeType,
    int Minutes);

public sealed class OvertimeAdjustmentRequest : OrganizationScopedRequest
{
    public Guid OvertimeEntryId { get; set; }
    public int AdjustmentMinutes { get; set; }
    public string Reason { get; set; } = string.Empty;
}
