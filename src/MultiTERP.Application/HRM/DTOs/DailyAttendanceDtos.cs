namespace MultiTERP.Application.HRM.DTOs;

/// <summary>Canonical status labels used by attendance records and requests.</summary>
public static class AttendanceStatusValues
{
    public const string Present = "Present";
    public const string Absent = "Absent";
    public const string Late = "Late";
    public const string HalfDay = "HalfDay";
    public const string Leave = "Leave";
    public const string OutOfOffice = "OutOfOffice";
    public const string Holiday = "Holiday";
    public const string WeeklyOff = "WeeklyOff";
    public const string MissingCheckIn = "MissingCheckIn";
    public const string MissingCheckOut = "MissingCheckOut";

    public static readonly string[] All =
    [
        Present, Absent, Late, HalfDay, Leave, OutOfOffice, Holiday, WeeklyOff,
        MissingCheckIn, MissingCheckOut
    ];

    public static bool TryCanonicalize(string? value, out string canonical)
    {
        canonical = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var key = value.Trim().Replace("-", string.Empty).Replace("_", string.Empty).Replace(" ", string.Empty);
        foreach (var status in All)
        {
            if (string.Equals(status, key, StringComparison.OrdinalIgnoreCase))
            {
                canonical = status;
                return true;
            }
        }

        if (string.Equals(key, "P", StringComparison.OrdinalIgnoreCase))
        {
            canonical = Present;
            return true;
        }
        if (string.Equals(key, "A", StringComparison.OrdinalIgnoreCase))
        {
            canonical = Absent;
            return true;
        }
        if (string.Equals(key, "HD", StringComparison.OrdinalIgnoreCase))
        {
            canonical = HalfDay;
            return true;
        }
        if (string.Equals(key, "L", StringComparison.OrdinalIgnoreCase))
        {
            canonical = Leave;
            return true;
        }
        if (string.Equals(key, "WO", StringComparison.OrdinalIgnoreCase))
        {
            canonical = WeeklyOff;
            return true;
        }
        if (string.Equals(key, "H", StringComparison.OrdinalIgnoreCase))
        {
            canonical = Holiday;
            return true;
        }
        if (string.Equals(key, "OutOfOffice", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(key, "OOO", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(key, "OutsideOffice", StringComparison.OrdinalIgnoreCase))
        {
            canonical = OutOfOffice;
            return true;
        }

        return false;
    }

    public static string CanonicalOr(string? value, string fallback) =>
        TryCanonicalize(value, out var canonical) ? canonical : fallback;
}

public static class AttendanceSourceValues
{
    public const string Manual = "Manual";
    public const string Biometric = "Biometric";
    public const string Mobile = "Mobile";
    public const string Import = "Import";
    public const string Bulk = "Bulk";
    public const string DeviceLog = "DeviceLog";
    public const string Regularization = "Regularization";
    public const string Correction = "Correction";

    public static readonly string[] All =
    [
        Manual, Biometric, Mobile, Import, Bulk, DeviceLog, Regularization, Correction
    ];

    public static bool TryCanonicalize(string? value, out string canonical)
    {
        canonical = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var key = value.Trim().Replace("-", string.Empty).Replace("_", string.Empty).Replace(" ", string.Empty);
        foreach (var source in All)
        {
            if (string.Equals(source, key, StringComparison.OrdinalIgnoreCase))
            {
                canonical = source;
                return true;
            }
        }

        return false;
    }
}

public sealed record AttendanceRecordDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? ShiftId,
    string? ShiftName,
    string? ShiftCode,
    TimeSpan? ShiftStartTime,
    TimeSpan? ShiftEndTime,
    TimeSpan? OfficeInTime,
    TimeSpan? OfficeOutTime,
    int GraceMinutes,
    DateTime AttendanceDate,
    DateTime? CheckInTime,
    DateTime? CheckOutTime,
    string Status,
    int WorkMinutes,
    int OvertimeMinutes,
    bool IsLate,
    bool IsEarlyOut,
    string Source,
    string? Remarks,
    bool IsCorrected,
    string? CorrectionReason,
    Guid? CorrectedBy,
    DateTime? CorrectedAt,
    DateTime CreationTime,
    DateTime? LastModificationTime,
    Guid? BranchId,
    Guid? DepartmentId,
    Guid? SectionId,
    string? BranchName,
    string? SectionName);

public sealed class AttendanceRecordRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public DateTime AttendanceDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
    public string Status { get; set; } = AttendanceStatusValues.Present;
    public string Source { get; set; } = AttendanceSourceValues.Manual;
    public string? Remarks { get; set; }
}

public sealed class AttendanceCorrectionRequest : OrganizationScopedRequest
{
    public DateTime? CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
    public string Status { get; set; } = AttendanceStatusValues.Present;
    public string CorrectionReason { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

public sealed record MissingAttendanceDto(
    Guid? RecordId,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    DateTime AttendanceDate,
    DateTime? CheckInTime,
    DateTime? CheckOutTime,
    string Status,
    string MissingType,
    bool HasRecord);

public sealed record AttendanceRegularizationDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    DateTime AttendanceDate,
    string RequestType,
    DateTime? RequestedCheckIn,
    DateTime? RequestedCheckOut,
    string RequestedStatus,
    string Reason,
    string Status,
    Guid? ApprovedBy,
    DateTime? ApprovedAt,
    string? ApproverRemarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class AttendanceRegularizationRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public DateTime AttendanceDate { get; set; } = DateTime.UtcNow.Date;
    public string RequestType { get; set; } = "Correction";
    public DateTime? RequestedCheckIn { get; set; }
    public DateTime? RequestedCheckOut { get; set; }
    public string RequestedStatus { get; set; } = AttendanceStatusValues.Present;
    public string Reason { get; set; } = string.Empty;
}

public sealed class AttendanceDecisionRequest : OrganizationScopedRequest
{
    public string? Remarks { get; set; }
}

public sealed record AttendancePunchDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    DateTime PunchTime,
    string PunchType,
    string Source,
    Guid? DeviceId,
    string? DeviceName,
    Guid? LocationId,
    string? LocationName,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class AttendancePunchRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public DateTime PunchTime { get; set; }
    public string PunchType { get; set; } = "CheckIn";
    public string Source { get; set; } = AttendanceSourceValues.Manual;
    public Guid? DeviceId { get; set; }
    public Guid? LocationId { get; set; }
    public string? Remarks { get; set; }
}

public sealed class BulkAttendanceRequest : OrganizationScopedRequest
{
    public DateTime FromDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime ToDate { get; set; } = DateTime.UtcNow.Date;
    public Guid? EmployeeId { get; set; }
    public bool OverwriteExisting { get; set; } = true;
}

public sealed record BulkAttendanceResultDto(
    int EmployeesProcessed,
    int DaysProcessed,
    int RecordsCreated,
    int RecordsUpdated,
    int RecordsSkipped,
    string Message);

public sealed record AttendanceImportErrorDto(
    int RowNumber,
    string EmployeeNo,
    string Message);

public sealed class AttendanceImportRequest : OrganizationScopedRequest
{
}

public sealed record AttendanceImportResultDto(
    bool Success,
    string Message,
    int TotalRows,
    int Imported,
    int Updated,
    int Skipped,
    int Failed,
    Guid? BatchId,
    IReadOnlyList<AttendanceImportErrorDto> Errors);

public sealed record AttendanceImportBatchDto(
    Guid Id,
    string FileName,
    string FileType,
    int TotalRows,
    int ImportedRows,
    int UpdatedRows,
    int SkippedRows,
    int FailedRows,
    string Status,
    string? ErrorSummary,
    DateTime ImportedAt);

public sealed record AttendanceDeviceLogDto(
    Guid Id,
    Guid? DeviceId,
    string? DeviceName,
    Guid? EmployeeId,
    string? EmployeeNo,
    string? EmployeeName,
    string? BiometricId,
    DateTime PunchTime,
    string PunchType,
    string? RawData,
    bool IsProcessed,
    string ProcessStatus,
    DateTime? ProcessedAt,
    string? ErrorMessage,
    string? Remarks,
    DateTime CreationTime);

public sealed class AttendanceDeviceLogRequest : OrganizationScopedRequest
{
    public Guid? DeviceId { get; set; }
    public Guid? EmployeeId { get; set; }
    public string? EmployeeNo { get; set; }
    public string? BiometricId { get; set; }
    public DateTime PunchTime { get; set; }
    public string PunchType { get; set; } = "CheckIn";
    public string? RawData { get; set; }
    public string? Remarks { get; set; }
}

public sealed class DeviceLogProcessRequest : OrganizationScopedRequest
{
    public Guid? DeviceId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public sealed record DeviceLogProcessResultDto(
    int TotalLogs,
    int Processed,
    int Failed,
    int Skipped,
    string Message);

public sealed record DailyAttendanceLookupsDto(
    IReadOnlyList<EmployeeMovementEmployeeDto> Employees,
    IReadOnlyList<HrmOptionDto> Devices,
    IReadOnlyList<HrmOptionDto> Locations,
    IReadOnlyList<HrmOptionDto> Shifts,
    IReadOnlyList<HrmOptionDto> Branches,
    IReadOnlyList<HrmOptionDto> Departments,
    IReadOnlyList<HrmOptionDto> Sections);

public sealed record AttendanceShiftPreviewDto(
    Guid? ShiftId,
    string? ShiftName,
    string? ShiftCode,
    TimeSpan? ShiftStartTime,
    TimeSpan? ShiftEndTime,
    DateTime? ShiftStart,
    DateTime? ShiftEnd,
    string TimingSource);
