using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IPunchMachineAttendanceService
{
    Task<IReadOnlyList<PunchMachineAttendanceRowDto>> GetCandidatesAsync(
        DateTime? fromDate,
        DateTime? toDate,
        Guid? employeeId,
        Guid? deviceId,
        CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<PunchMachineAttendanceResultDto> ProcessAsync(
        PunchMachineAttendanceRequest request,
        CancellationToken cancellationToken = default);
}

public interface IAttendanceMonitoringService
{
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);

    Task<DateTime> GetDefaultDateAsync(CancellationToken cancellationToken = default);

    Task<AttendanceDashboardDto> GetDashboardAsync(
        DateTime? date,
        CancellationToken cancellationToken = default);

    Task<AttendanceDashboardDto> GetDashboardAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetPresentAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetPresentAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetAbsentAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetAbsentAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetLateAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetLateAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetEarlyOutAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetEarlyOutAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetMissingPunchAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetMissingPunchAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetOnLeaveAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetOnLeaveAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetOutOfOfficeAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetOutOfOfficeAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<AttendanceLiveSnapshotDto> GetLiveAsync(
        DateTime? date,
        CancellationToken cancellationToken = default);

    Task<AttendanceLiveSnapshotDto> GetLiveAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<EmployeeAttendanceHistoryDto> GetHistoryAsync(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        string? status,
        CancellationToken cancellationToken = default);

    Task<EmployeeAttendanceHistoryDto> GetHistoryAsync(
        AttendanceMonitoringFilterRequest filter,
        string? status,
        CancellationToken cancellationToken = default);
}
