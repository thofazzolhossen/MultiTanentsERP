using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

public sealed class AttendancePolicy : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int LateGraceMinutes { get; set; }
    public int EarlyLeavingGraceMinutes { get; set; }
    public decimal StandardWorkHours { get; set; } = 8m;
    public decimal HalfDayHours { get; set; } = 4m;

    public bool OvertimeEnabled { get; set; }
    public int OvertimeAfterMinutes { get; set; }

    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ShiftSchedule : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid ShiftId { get; set; }
    public Shift? Shift { get; set; }

    public string Title { get; set; } = string.Empty;
    public decimal WorkingHours { get; set; } = 8m;
    public int BreakMinutes { get; set; }
    public int GraceMinutes { get; set; }
    public int OvertimeAfterMinutes { get; set; }
    public bool IsFlexible { get; set; }

    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }

    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class EmployeeShiftAssignment : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public Guid ShiftId { get; set; }
    public Shift? Shift { get; set; }

    public Guid? ShiftScheduleId { get; set; }
    public ShiftSchedule? ShiftSchedule { get; set; }

    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }

    public string? Remarks { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ShiftRotation : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public List<ShiftRotationItem> Items { get; set; } = [];
}

public sealed class ShiftRotationItem : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid ShiftRotationId { get; set; }
    public ShiftRotation? ShiftRotation { get; set; }

    public Guid ShiftId { get; set; }
    public Shift? Shift { get; set; }

    public int Sequence { get; set; }
    public int Days { get; set; } = 1;
}

public sealed class WeeklyOffSetup : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string DaysCsv { get; set; } = "Sunday";
    public DateTime? EffectiveFrom { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class HolidayCalendar : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string HolidayType { get; set; } = "Company";
    public DateTime HolidayDate { get; set; } = DateTime.UtcNow.Date;
    public string? Description { get; set; }
    public bool IsRecurringAnnually { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class GraceTimeSetup : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string GraceType { get; set; } = "LateArrival";
    public int GraceMinutes { get; set; } = 10;
    public int MaxOccurrencesPerMonth { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class OfficeTimeSetup : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public TimeSpan StartTime { get; set; } = new(9, 0, 0);
    public TimeSpan EndTime { get; set; } = new(17, 0, 0);
    public int BreakMinutes { get; set; }
    public int LateGraceMinutes { get; set; }
    public int EarlyGraceMinutes { get; set; }
    public decimal StandardWorkHours { get; set; } = 8m;
    public decimal HalfDayHours { get; set; } = 4m;
    public bool OvertimeEnabled { get; set; }
    public int OvertimeAfterMinutes { get; set; }
    public bool IsDefault { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class LateEarlyOutPolicy : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int LateAfterMinutes { get; set; } = 10;
    public int EarlyOutBeforeMinutes { get; set; } = 10;
    public int LateMarksForHalfDay { get; set; } = 3;
    public int LateMarksForFullDay { get; set; } = 6;
    public int EarlyOutMarksForHalfDay { get; set; } = 3;
    public int EarlyOutMarksForFullDay { get; set; } = 6;
    public bool DeductionEnabled { get; set; } = true;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class OvertimePolicy : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string OvertimeType { get; set; } = "Weekday";
    public int MinimumMinutes { get; set; } = 30;
    public int RoundingMinutes { get; set; } = 15;
    public decimal RateMultiplier { get; set; } = 1.5m;
    public int MaxMinutesPerDay { get; set; } = 240;
    public bool RequireApproval { get; set; }
    public bool IsDefault { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class AttendanceDeviceSetup : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string DeviceType { get; set; } = "Biometric";
    public string SerialNumber { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public int? Port { get; set; }
    public string? Location { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class AttendanceLocationSetup : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Address { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public int GeofenceRadiusMeters { get; set; } = 100;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
