using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class AttendanceMappings
{
    private static readonly string[] DayOrder =
    {
        "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"
    };

    public static AttendancePolicyDto ToDto(this AttendancePolicy entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.Description,
            entity.LateGraceMinutes,
            entity.EarlyLeavingGraceMinutes,
            entity.StandardWorkHours,
            entity.HalfDayHours,
            entity.OvertimeEnabled,
            entity.OvertimeAfterMinutes,
            entity.IsDefault,
            entity.IsActive,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this AttendancePolicy entity, AttendancePolicyRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.Description = Clean(request.Description);
        entity.LateGraceMinutes = request.LateGraceMinutes;
        entity.EarlyLeavingGraceMinutes = request.EarlyLeavingGraceMinutes;
        entity.StandardWorkHours = request.StandardWorkHours;
        entity.HalfDayHours = request.HalfDayHours;
        entity.OvertimeEnabled = request.OvertimeEnabled;
        entity.OvertimeAfterMinutes = request.OvertimeAfterMinutes;
        entity.IsDefault = request.IsDefault;
        entity.IsActive = request.IsActive;
    }

    public static ShiftScheduleDto ToDto(this ShiftSchedule entity) =>
        new(
            entity.Id,
            entity.ShiftId,
            entity.Shift?.Name ?? string.Empty,
            entity.Shift?.Code,
            entity.Shift?.StartTime,
            entity.Shift?.EndTime,
            entity.Title,
            entity.WorkingHours,
            entity.BreakMinutes,
            entity.GraceMinutes,
            entity.OvertimeAfterMinutes,
            entity.IsFlexible,
            entity.EffectiveFrom,
            entity.EffectiveTo,
            entity.Description,
            entity.IsActive,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this ShiftSchedule entity, ShiftScheduleRequest request)
    {
        entity.ShiftId = request.ShiftId;
        entity.Title = request.Title.Trim();
        entity.WorkingHours = request.WorkingHours;
        entity.BreakMinutes = request.BreakMinutes;
        entity.GraceMinutes = request.GraceMinutes;
        entity.OvertimeAfterMinutes = request.OvertimeAfterMinutes;
        entity.IsFlexible = request.IsFlexible;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.EffectiveTo = request.EffectiveTo?.Date;
        entity.Description = Clean(request.Description);
        entity.IsActive = request.IsActive;
    }

    public static EmployeeShiftAssignmentDto ToDto(this EmployeeShiftAssignment entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            entity.Employee?.FullName() ?? string.Empty,
            entity.ShiftId,
            entity.Shift?.Name ?? string.Empty,
            entity.Shift?.Code,
            entity.ShiftScheduleId,
            entity.ShiftSchedule?.Title,
            entity.EffectiveFrom,
            entity.EffectiveTo,
            entity.Remarks,
            entity.IsActive,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this EmployeeShiftAssignment entity, EmployeeShiftAssignmentRequest request)
    {
        entity.EmployeeId = request.EmployeeId;
        entity.ShiftId = request.ShiftId;
        entity.ShiftScheduleId = request.ShiftScheduleId;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.EffectiveTo = request.EffectiveTo?.Date;
        entity.Remarks = Clean(request.Remarks);
        entity.IsActive = request.IsActive;
    }

    public static ShiftRotationDto ToDto(this ShiftRotation entity)
    {
        var items = entity.Items
            .OrderBy(i => i.Sequence)
            .Select(i => i.ToDto())
            .ToList();

        return new ShiftRotationDto(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.StartDate,
            entity.Description,
            entity.IsActive,
            items.Sum(i => i.Days),
            items,
            entity.CreationTime,
            entity.LastModificationTime);
    }

    public static ShiftRotationItemDto ToDto(this ShiftRotationItem entity) =>
        new(
            entity.Id,
            entity.ShiftId,
            entity.Shift?.Name ?? string.Empty,
            entity.Shift?.Code,
            entity.Sequence,
            entity.Days);

    public static void Apply(this ShiftRotation entity, ShiftRotationRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.StartDate = request.StartDate.Date;
        entity.Description = Clean(request.Description);
        entity.IsActive = request.IsActive;
    }

    public static WeeklyOffSetupDto ToDto(this WeeklyOffSetup entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            ParseDays(entity.DaysCsv),
            entity.EffectiveFrom,
            entity.Description,
            entity.IsActive,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this WeeklyOffSetup entity, WeeklyOffSetupRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.DaysCsv = NormalizeDays(request.Days);
        entity.EffectiveFrom = request.EffectiveFrom?.Date;
        entity.Description = Clean(request.Description);
        entity.IsActive = request.IsActive;
    }

    public static HolidayCalendarDto ToDto(this HolidayCalendar entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.HolidayType,
            entity.HolidayDate,
            entity.Description,
            entity.IsRecurringAnnually,
            entity.IsActive,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this HolidayCalendar entity, HolidayCalendarRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.HolidayType = request.HolidayType.Trim();
        entity.HolidayDate = request.HolidayDate.Date;
        entity.Description = Clean(request.Description);
        entity.IsRecurringAnnually = request.IsRecurringAnnually;
        entity.IsActive = request.IsActive;
    }

    public static GraceTimeSetupDto ToDto(this GraceTimeSetup entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.GraceType,
            entity.GraceMinutes,
            entity.MaxOccurrencesPerMonth,
            entity.EffectiveFrom,
            entity.Description,
            entity.IsActive,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this GraceTimeSetup entity, GraceTimeSetupRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.GraceType = request.GraceType.Trim();
        entity.GraceMinutes = request.GraceMinutes;
        entity.MaxOccurrencesPerMonth = request.MaxOccurrencesPerMonth;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.Description = Clean(request.Description);
        entity.IsActive = request.IsActive;
    }

    public static OfficeTimeSetupDto ToDto(this OfficeTimeSetup entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.StartTime,
            entity.EndTime,
            entity.BreakMinutes,
            entity.LateGraceMinutes,
            entity.EarlyGraceMinutes,
            entity.StandardWorkHours,
            entity.HalfDayHours,
            entity.OvertimeEnabled,
            entity.OvertimeAfterMinutes,
            entity.IsDefault,
            entity.Description,
            entity.IsActive,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this OfficeTimeSetup entity, OfficeTimeSetupRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.StartTime = request.StartTime;
        entity.EndTime = request.EndTime;
        entity.BreakMinutes = request.BreakMinutes;
        entity.LateGraceMinutes = request.LateGraceMinutes;
        entity.EarlyGraceMinutes = request.EarlyGraceMinutes;
        entity.StandardWorkHours = request.StandardWorkHours;
        entity.HalfDayHours = request.HalfDayHours;
        entity.OvertimeEnabled = request.OvertimeEnabled;
        entity.OvertimeAfterMinutes = request.OvertimeAfterMinutes;
        entity.IsDefault = request.IsDefault;
        entity.Description = Clean(request.Description);
        entity.IsActive = request.IsActive;
    }

    public static LateEarlyOutPolicyDto ToDto(this LateEarlyOutPolicy entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.LateAfterMinutes,
            entity.EarlyOutBeforeMinutes,
            entity.LateMarksForHalfDay,
            entity.LateMarksForFullDay,
            entity.EarlyOutMarksForHalfDay,
            entity.EarlyOutMarksForFullDay,
            entity.DeductionEnabled,
            entity.EffectiveFrom,
            entity.Description,
            entity.IsActive,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this LateEarlyOutPolicy entity, LateEarlyOutPolicyRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.LateAfterMinutes = request.LateAfterMinutes;
        entity.EarlyOutBeforeMinutes = request.EarlyOutBeforeMinutes;
        entity.LateMarksForHalfDay = request.LateMarksForHalfDay;
        entity.LateMarksForFullDay = request.LateMarksForFullDay;
        entity.EarlyOutMarksForHalfDay = request.EarlyOutMarksForHalfDay;
        entity.EarlyOutMarksForFullDay = request.EarlyOutMarksForFullDay;
        entity.DeductionEnabled = request.DeductionEnabled;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.Description = Clean(request.Description);
        entity.IsActive = request.IsActive;
    }

    public static OvertimePolicyDto ToDto(this OvertimePolicy entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.OvertimeType,
            entity.MinimumMinutes,
            entity.RoundingMinutes,
            entity.RateMultiplier,
            entity.MaxMinutesPerDay,
            entity.RequireApproval,
            entity.IsDefault,
            entity.EffectiveFrom,
            entity.Description,
            entity.IsActive,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this OvertimePolicy entity, OvertimePolicyRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.OvertimeType = request.OvertimeType.Trim();
        entity.MinimumMinutes = request.MinimumMinutes;
        entity.RoundingMinutes = request.RoundingMinutes;
        entity.RateMultiplier = request.RateMultiplier;
        entity.MaxMinutesPerDay = request.MaxMinutesPerDay;
        entity.RequireApproval = request.RequireApproval;
        entity.IsDefault = request.IsDefault;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.Description = Clean(request.Description);
        entity.IsActive = request.IsActive;
    }

    public static AttendanceDeviceSetupDto ToDto(this AttendanceDeviceSetup entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.DeviceType,
            entity.SerialNumber,
            entity.IpAddress,
            entity.Port,
            entity.Location,
            entity.Description,
            entity.IsActive,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this AttendanceDeviceSetup entity, AttendanceDeviceSetupRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.DeviceType = request.DeviceType.Trim();
        entity.SerialNumber = request.SerialNumber.Trim();
        entity.IpAddress = Clean(request.IpAddress);
        entity.Port = request.Port;
        entity.Location = Clean(request.Location);
        entity.Description = Clean(request.Description);
        entity.IsActive = request.IsActive;
    }

    public static AttendanceLocationSetupDto ToDto(this AttendanceLocationSetup entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.Address,
            entity.Latitude,
            entity.Longitude,
            entity.GeofenceRadiusMeters,
            entity.Description,
            entity.IsActive,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this AttendanceLocationSetup entity, AttendanceLocationSetupRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.Address = Clean(request.Address);
        entity.Latitude = request.Latitude;
        entity.Longitude = request.Longitude;
        entity.GeofenceRadiusMeters = request.GeofenceRadiusMeters;
        entity.Description = Clean(request.Description);
        entity.IsActive = request.IsActive;
    }

    public static IReadOnlyList<string> ParseDays(string? daysCsv) =>
        string.IsNullOrWhiteSpace(daysCsv)
            ? []
            : daysCsv
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(day => Array.FindIndex(DayOrder, d => string.Equals(d, day, StringComparison.OrdinalIgnoreCase)))
                .ToList();

    public static string NormalizeDays(IEnumerable<string>? days)
    {
        var normalized = (days ?? [])
            .Where(day => !string.IsNullOrWhiteSpace(day))
            .Select(day => DayOrder.FirstOrDefault(d => string.Equals(d, day.Trim(), StringComparison.OrdinalIgnoreCase)))
            .Where(day => day is not null)
            .Select(day => day!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(day => Array.IndexOf(DayOrder, day))
            .ToList();

        return string.Join(",", normalized);
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
