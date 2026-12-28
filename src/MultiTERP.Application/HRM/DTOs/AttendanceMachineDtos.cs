namespace MultiTERP.Application.HRM.DTOs;

public sealed record EmployeeBiometricMappingDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string BiometricId,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeeBiometricMappingRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public string BiometricId { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

public sealed record UnmatchedPunchDto(
    Guid Id,
    Guid? DeviceId,
    string? DeviceName,
    string? BiometricId,
    string? EmployeeNo,
    DateTime PunchTime,
    string PunchType,
    string ProcessStatus,
    string QueueReason,
    string? ErrorMessage,
    string? RawData,
    string? Remarks,
    DateTime CreationTime);

public sealed class AssignUnmatchedPunchRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public bool SaveBiometricMapping { get; set; } = true;
}

public sealed record AssignUnmatchedPunchResultDto(
    Guid LogId,
    Guid EmployeeId,
    string EmployeeNo,
    string ProcessStatus,
    bool Processed,
    bool MappingSaved,
    string Message);

public sealed record DeviceConnectionCodeDto(
    Guid DeviceId,
    string DeviceName,
    string DeviceCode,
    string DeviceType,
    string? Location,
    bool IsActive,
    bool HasConnectionCode,
    string? ConnectionCodePrefix,
    DateTime? CodeCreatedAt,
    DateTime? LastSeenAtUtc,
    DateTime? LastPunchAtUtc);

public sealed record DeviceConnectionCodeIssuedDto(
    Guid DeviceId,
    string DeviceName,
    string DeviceCode,
    string ConnectionCode,
    string ConnectionCodePrefix,
    string PunchEndpoint,
    string HeartbeatEndpoint,
    string HeaderName,
    string Message);

public sealed record DeviceSyncStatusRowDto(
    Guid DeviceId,
    string DeviceName,
    string DeviceCode,
    string DeviceType,
    string? Location,
    bool IsActive,
    bool IsOnline,
    string ConnectionState,
    bool HasConnectionCode,
    string? ConnectionCodePrefix,
    DateTime? LastSeenAtUtc,
    DateTime? LastDataReceivedAtUtc,
    DateTime? LastPunchAtUtc,
    string? LastIpAddress,
    int TotalLogs,
    int PendingLogs,
    int FailedLogs,
    int ProcessedLogs,
    int SkippedLogs);

public sealed record DeviceSyncOverviewDto(
    DateTime GeneratedAtUtc,
    int OnlineThresholdMinutes,
    int TotalDevices,
    int ActiveDevices,
    int OnlineDevices,
    int OfflineDevices,
    int NeverConnectedDevices,
    int PendingPunches,
    int FailedPunches,
    IReadOnlyList<DeviceSyncStatusRowDto> Devices);

public sealed class AttendanceDevicePunchBatchRequest : OrganizationScopedRequest
{
    public List<AttendanceDevicePunchInput> Punches { get; set; } = [];
}

public sealed class AttendanceDevicePunchInput : OrganizationScopedRequest
{
    public string? BiometricId { get; set; }
    /// <summary>Alias for the machine user ID; used when BiometricId is not supplied.</summary>
    public string? UserId { get; set; }
    public string? EmployeeNo { get; set; }
    public DateTime PunchTime { get; set; }
    public string PunchType { get; set; } = "CheckIn";
    public string? RawData { get; set; }
    public string? Remarks { get; set; }
}

public sealed record AttendanceDevicePunchIngestResultDto(
    string Status,
    string Message,
    Guid? DeviceId,
    string? DeviceName,
    int Received,
    int Accepted,
    int Duplicates,
    int Invalid,
    int Matched,
    int Unmatched,
    IReadOnlyList<string> Errors)
{
    public bool Success => Status == AttendanceDeviceIngestStatus.Accepted;
}

public sealed record AttendanceDeviceHeartbeatResultDto(
    string Status,
    string Message,
    Guid? DeviceId,
    string? DeviceName,
    DateTime? LastSeenAtUtc)
{
    public bool Success => Status == AttendanceDeviceIngestStatus.Accepted;
}

public static class AttendanceDeviceIngestStatus
{
    public const string Accepted = "Accepted";
    public const string Unauthorized = "Unauthorized";
    public const string Disabled = "Disabled";
    public const string Invalid = "Invalid";
    public const string Failed = "Failed";
}

public static class AttendanceDeviceConnectionDefaults
{
    public const string HeaderName = "X-Device-Code";
    public const string PunchEndpoint = "/api/attendance/device/punches";
    public const string SinglePunchEndpoint = "/api/attendance/device/punch";
    public const string HeartbeatEndpoint = "/api/attendance/device/heartbeat";
    public const int OnlineThresholdMinutes = 5;
}
