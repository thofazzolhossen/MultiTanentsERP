namespace MultiTERP.Application.HRM.DTOs;

/// <summary>Request to derive Present attendance records from punch machine punches.</summary>
public sealed class PunchMachineAttendanceRequest : OrganizationScopedRequest
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public Guid? EmployeeId { get; set; }
    public Guid? DeviceId { get; set; }
    public bool ProcessPendingLogs { get; set; } = true;
}

/// <summary>Preview of a punch machine employee/day combination and what processing will do.</summary>
public sealed record PunchMachineAttendanceRowDto(
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    DateTime AttendanceDate,
    DateTime? FirstPunch,
    DateTime? LastPunch,
    int PunchCount,
    string? DeviceName,
    string? ExistingStatus,
    string? ExistingSource,
    bool AlreadyPresent,
    string Action);

public sealed record PunchMachineAttendanceResultDto(
    int LogsProcessed,
    int LogsSkipped,
    int LogsFailed,
    int PunchesFound,
    int RecordsCreated,
    int RecordsUpdated,
    int RecordsSkipped,
    string Message);
