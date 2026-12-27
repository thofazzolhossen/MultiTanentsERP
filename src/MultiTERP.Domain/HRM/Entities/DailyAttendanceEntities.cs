using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

/// <summary>Daily attendance record for one employee on one date.</summary>
public sealed partial class AttendanceRecord : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    /// <summary>Organizational snapshot captured when attendance was recorded.</summary>
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public Guid? SectionId { get; set; }
    public Section? Section { get; set; }

    /// <summary>Effective shift resolved for the attendance date, if one was available.</summary>
    public Guid? ShiftId { get; set; }
    public Shift? Shift { get; set; }

    /// <summary>Snapshot of the resolved shift so history stays readable after the shift changes.</summary>
    public string? ShiftName { get; set; }
    public string? ShiftCode { get; set; }
    public TimeSpan? ShiftStartTime { get; set; }
    public TimeSpan? ShiftEndTime { get; set; }

    public DateTime AttendanceDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
    public string Status { get; set; } = "Present";
    public int WorkMinutes { get; set; }
    public int OvertimeMinutes { get; set; }
    public bool IsLate { get; set; }
    public bool IsEarlyOut { get; set; }
    public string Source { get; set; } = "Manual";
    public string? Remarks { get; set; }

    public bool IsCorrected { get; set; }
    public string? CorrectionReason { get; set; }
    public Guid? CorrectedBy { get; set; }
    public DateTime? CorrectedAt { get; set; }
}

/// <summary>Raw check-in / check-out punch captured for an employee.</summary>
public sealed partial class AttendancePunch : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    /// <summary>Organizational snapshot captured when the punch was recorded.</summary>
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public Guid? SectionId { get; set; }
    public Section? Section { get; set; }

    public DateTime PunchTime { get; set; }
    public string PunchType { get; set; } = "CheckIn";
    public string Source { get; set; } = "Manual";

    public Guid? DeviceId { get; set; }
    public AttendanceDeviceSetup? Device { get; set; }

    public Guid? LocationId { get; set; }
    public AttendanceLocationSetup? Location { get; set; }

    public string? Remarks { get; set; }
}

/// <summary>Raw log row received from a biometric or attendance device.</summary>
public sealed partial class AttendanceDeviceLog : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid? DeviceId { get; set; }
    public AttendanceDeviceSetup? Device { get; set; }

    public Guid? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public string? EmployeeNo { get; set; }
    public string? BiometricId { get; set; }
    public DateTime PunchTime { get; set; }
    public string PunchType { get; set; } = "CheckIn";
    public string? RawData { get; set; }

    public bool IsProcessed { get; set; }
    public string ProcessStatus { get; set; } = "Pending";
    public DateTime? ProcessedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public string? Remarks { get; set; }
}

/// <summary>Employee request to regularize an attendance day.</summary>
public sealed partial class AttendanceRegularization : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime AttendanceDate { get; set; } = DateTime.UtcNow.Date;
    public string RequestType { get; set; } = "Correction";
    public DateTime? RequestedCheckIn { get; set; }
    public DateTime? RequestedCheckOut { get; set; }
    public string RequestedStatus { get; set; } = "Present";
    public string Reason { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";
    public Guid? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ApproverRemarks { get; set; }
}

/// <summary>Summary of an attendance file import.</summary>
public sealed partial class AttendanceImportBatch : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string FileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public int TotalRows { get; set; }
    public int ImportedRows { get; set; }
    public int UpdatedRows { get; set; }
    public int SkippedRows { get; set; }
    public int FailedRows { get; set; }
    public string Status { get; set; } = "Completed";
    public string? ErrorSummary { get; set; }
    public Guid? ImportedBy { get; set; }
    public DateTime ImportedAt { get; set; } = DateTime.UtcNow;
}
