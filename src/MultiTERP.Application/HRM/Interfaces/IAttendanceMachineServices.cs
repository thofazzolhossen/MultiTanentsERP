using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IEmployeeBiometricMappingService
{
    Task<IReadOnlyList<EmployeeBiometricMappingDto>> GetAllAsync(
        string? search,
        CancellationToken cancellationToken = default);
    Task<EmployeeBiometricMappingDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeBiometricMappingDto> CreateAsync(
        EmployeeBiometricMappingRequest request,
        CancellationToken cancellationToken = default);
    Task UpdateAsync(
        Guid id,
        EmployeeBiometricMappingRequest request,
        CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IAttendancePunchQueueService
{
    Task<IReadOnlyList<UnmatchedPunchDto>> GetQueueAsync(
        Guid? deviceId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<AssignUnmatchedPunchResultDto> AssignAndReprocessAsync(
        Guid logId,
        AssignUnmatchedPunchRequest request,
        CancellationToken cancellationToken = default);
    Task<DeviceLogProcessResultDto> ReprocessAsync(
        DeviceLogProcessRequest request,
        CancellationToken cancellationToken = default);
}

public interface IDeviceConnectionService
{
    Task<IReadOnlyList<DeviceConnectionCodeDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<DeviceConnectionCodeIssuedDto> GenerateCodeAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default);
    Task RevokeCodeAsync(Guid deviceId, CancellationToken cancellationToken = default);
}

public interface IDeviceSyncStatusService
{
    Task<DeviceSyncOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);
}

public interface IAttendanceDeviceIngressService
{
    Task<AttendanceDevicePunchIngestResultDto> IngestPunchAsync(
        string? deviceCode,
        AttendanceDevicePunchInput? punch,
        string? ipAddress,
        CancellationToken cancellationToken = default);
    Task<AttendanceDevicePunchIngestResultDto> IngestPunchesAsync(
        string? deviceCode,
        AttendanceDevicePunchBatchRequest? request,
        string? ipAddress,
        CancellationToken cancellationToken = default);
    Task<AttendanceDeviceHeartbeatResultDto> HeartbeatAsync(
        string? deviceCode,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
