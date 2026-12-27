using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

/// <summary>
/// Maps a biometric machine user ID (the ID enrolled on the device) to an
/// employee so raw device punches can be matched automatically.
/// </summary>
public sealed partial class EmployeeBiometricMapping : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public string BiometricId { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

/// <summary>
/// API credential and connectivity state for an attendance device. Only the
/// SHA-256 hash of the generated connection code is persisted.
/// </summary>
public sealed partial class AttendanceDeviceConnection : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid DeviceId { get; set; }
    public AttendanceDeviceSetup? Device { get; set; }

    public string ConnectionCodeHash { get; set; } = string.Empty;
    public string ConnectionCodePrefix { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;

    public DateTime? LastSeenAtUtc { get; set; }
    public DateTime? LastPunchAtUtc { get; set; }
    public string? LastIpAddress { get; set; }
    public string? Remarks { get; set; }
}
