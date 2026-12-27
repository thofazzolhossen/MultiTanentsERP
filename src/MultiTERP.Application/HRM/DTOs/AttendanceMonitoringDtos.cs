namespace MultiTERP.Application.HRM.DTOs;

public sealed class AttendanceMonitoringFilterRequest
{
    public DateTime? Date { get; set; }
    public Guid? EmployeeId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public Guid[] BranchIds { get; set; } = [];
    public Guid[] DepartmentIds { get; set; } = [];
    public Guid[] SectionIds { get; set; } = [];
    public Guid[] EmployeeIds { get; set; } = [];
}

public sealed record AttendanceDepartmentSummaryDto(
    string DepartmentName,
    int TotalEmployees,
    int Present,
    int Absent,
    int Late,
    int OnLeave,
    int MissingPunch,
    decimal AttendanceRate);

public sealed record AttendanceStatusBreakdownDto(
    string Status,
    int Count);

public sealed record AttendanceDashboardDto(
    DateTime Date,
    int TotalEmployees,
    int Present,
    int Absent,
    int NotMarked,
    int Late,
    int EarlyOut,
    int HalfDay,
    int MissingPunch,
    int OnLeave,
    int OutOfOffice,
    int Holiday,
    int WeeklyOff,
    decimal AttendanceRate,
    IReadOnlyList<AttendanceDepartmentSummaryDto> Departments,
    IReadOnlyList<AttendanceStatusBreakdownDto> StatusBreakdown)
{
    public DateTime FromDate { get; init; }
    public DateTime ToDate { get; init; }
}

public sealed record AttendanceMonitoringRowDto(
    Guid? RecordId,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    string? DesignationName,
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
    string? BranchName = null,
    string? SectionName = null);

public sealed record AttendanceLivePunchDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    DateTime PunchTime,
    string PunchType,
    string Source,
    string? DeviceName,
    string? LocationName);

public sealed record AttendanceLiveSnapshotDto(
    DateTime AsOf,
    DateTime Date,
    int PresentToday,
    int CurrentlyIn,
    int TotalPunches,
    IReadOnlyList<AttendanceLivePunchDto> Punches)
{
    public DateTime FromDate { get; init; }
    public DateTime ToDate { get; init; }
}

public sealed record EmployeeAttendanceHistoryDto(
    Guid? EmployeeId,
    string? EmployeeNo,
    string? EmployeeName,
    DateTime FromDate,
    DateTime ToDate,
    int TotalRecords,
    int PresentDays,
    int AbsentDays,
    int LateDays,
    int HalfDays,
    int LeaveDays,
    int MissingPunchDays,
    int TotalWorkMinutes,
    IReadOnlyList<AttendanceMonitoringRowDto> Records);
