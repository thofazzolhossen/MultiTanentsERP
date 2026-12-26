namespace MultiTERP.Application.HRM.DTOs;

public sealed record AttendancePolicyDto(
    Guid Id,
    string Name,
    string Code,
    string? Description,
    int LateGraceMinutes,
    int EarlyLeavingGraceMinutes,
    decimal StandardWorkHours,
    decimal HalfDayHours,
    bool OvertimeEnabled,
    int OvertimeAfterMinutes,
    bool IsDefault,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class AttendancePolicyRequest
{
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

public sealed record ShiftScheduleDto(
    Guid Id,
    Guid ShiftId,
    string ShiftName,
    string? ShiftCode,
    TimeSpan? ShiftStartTime,
    TimeSpan? ShiftEndTime,
    string Title,
    decimal WorkingHours,
    int BreakMinutes,
    int GraceMinutes,
    int OvertimeAfterMinutes,
    bool IsFlexible,
    DateTime EffectiveFrom,
    DateTime? EffectiveTo,
    string? Description,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class ShiftScheduleRequest
{
    public Guid ShiftId { get; set; }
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

public sealed record EmployeeShiftAssignmentDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    Guid ShiftId,
    string ShiftName,
    string? ShiftCode,
    Guid? ShiftScheduleId,
    string? ShiftScheduleTitle,
    DateTime EffectiveFrom,
    DateTime? EffectiveTo,
    string? Remarks,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeeShiftAssignmentRequest
{
    public Guid EmployeeId { get; set; }
    public Guid ShiftId { get; set; }
    public Guid? ShiftScheduleId { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public string? Remarks { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record ShiftRotationItemDto(
    Guid Id,
    Guid ShiftId,
    string ShiftName,
    string? ShiftCode,
    int Sequence,
    int Days);

public sealed record ShiftRotationDto(
    Guid Id,
    string Name,
    string Code,
    DateTime StartDate,
    string? Description,
    bool IsActive,
    int CycleDays,
    IReadOnlyList<ShiftRotationItemDto> Items,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class ShiftRotationItemRequest
{
    public Guid ShiftId { get; set; }
    public int Sequence { get; set; }
    public int Days { get; set; } = 1;
}

public sealed class ShiftRotationRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public List<ShiftRotationItemRequest> Items { get; set; } = [];
}

public sealed record WeeklyOffSetupDto(
    Guid Id,
    string Name,
    string Code,
    IReadOnlyList<string> Days,
    DateTime? EffectiveFrom,
    string? Description,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class WeeklyOffSetupRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public List<string> Days { get; set; } = [];
    public DateTime? EffectiveFrom { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record HolidayCalendarDto(
    Guid Id,
    string Name,
    string HolidayType,
    DateTime HolidayDate,
    string? Description,
    bool IsRecurringAnnually,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class HolidayCalendarRequest
{
    public string Name { get; set; } = string.Empty;
    public string HolidayType { get; set; } = "Company";
    public DateTime HolidayDate { get; set; } = DateTime.UtcNow.Date;
    public string? Description { get; set; }
    public bool IsRecurringAnnually { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record GraceTimeSetupDto(
    Guid Id,
    string Name,
    string Code,
    string GraceType,
    int GraceMinutes,
    int MaxOccurrencesPerMonth,
    DateTime EffectiveFrom,
    string? Description,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class GraceTimeSetupRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string GraceType { get; set; } = "LateArrival";
    public int GraceMinutes { get; set; } = 10;
    public int MaxOccurrencesPerMonth { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record OfficeTimeSetupDto(
    Guid Id,
    string Name,
    string Code,
    TimeSpan StartTime,
    TimeSpan EndTime,
    int BreakMinutes,
    int LateGraceMinutes,
    int EarlyGraceMinutes,
    decimal StandardWorkHours,
    decimal HalfDayHours,
    bool OvertimeEnabled,
    int OvertimeAfterMinutes,
    bool IsDefault,
    string? Description,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class OfficeTimeSetupRequest
{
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

public sealed record LateEarlyOutPolicyDto(
    Guid Id,
    string Name,
    string Code,
    int LateAfterMinutes,
    int EarlyOutBeforeMinutes,
    int LateMarksForHalfDay,
    int LateMarksForFullDay,
    int EarlyOutMarksForHalfDay,
    int EarlyOutMarksForFullDay,
    bool DeductionEnabled,
    DateTime EffectiveFrom,
    string? Description,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class LateEarlyOutPolicyRequest
{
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

public sealed record OvertimePolicyDto(
    Guid Id,
    string Name,
    string Code,
    string OvertimeType,
    int MinimumMinutes,
    int RoundingMinutes,
    decimal RateMultiplier,
    int MaxMinutesPerDay,
    bool RequireApproval,
    bool IsDefault,
    DateTime EffectiveFrom,
    string? Description,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class OvertimePolicyRequest
{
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

public sealed record AttendanceDeviceSetupDto(
    Guid Id,
    string Name,
    string Code,
    string DeviceType,
    string SerialNumber,
    string? IpAddress,
    int? Port,
    string? Location,
    string? Description,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class AttendanceDeviceSetupRequest
{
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

public sealed record AttendanceLocationSetupDto(
    Guid Id,
    string Name,
    string Code,
    string? Address,
    decimal Latitude,
    decimal Longitude,
    int GeofenceRadiusMeters,
    string? Description,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class AttendanceLocationSetupRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Address { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public int GeofenceRadiusMeters { get; set; } = 100;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record AttendanceLookupsDto(
    IReadOnlyList<HrmOptionDto> Shifts,
    IReadOnlyList<EmployeeMovementEmployeeDto> Employees,
    IReadOnlyList<HrmOptionDto> ShiftSchedules);
