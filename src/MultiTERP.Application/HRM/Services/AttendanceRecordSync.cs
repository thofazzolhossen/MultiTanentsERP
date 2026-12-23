using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal enum AttendanceSyncOutcome
{
    Created,
    Updated,
    Skipped
}

/// <summary>
/// Shared helper that derives an <see cref="AttendanceRecord"/> for one employee
/// and one date from punch data, shift timing, schedules and attendance policy.
/// </summary>
internal static class AttendanceRecordSync
{
    public static async Task<bool> IsWeeklyOffAsync(
        IApplicationDbContext db,
        DateTime date,
        CancellationToken cancellationToken)
    {
        var dayName = date.Date.DayOfWeek.ToString();
        var setups = await db.WeeklyOffSetups
            .AsNoTracking()
            .Where(x => x.IsActive)
            .ToListAsync(cancellationToken);

        return setups.Any(setup => setup.DaysCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(day => string.Equals(day, dayName, StringComparison.OrdinalIgnoreCase)));
    }

    public static async Task<bool> IsHolidayAsync(
        IApplicationDbContext db,
        DateTime date,
        CancellationToken cancellationToken)
    {
        var target = date.Date;
        var holidays = await db.HolidayCalendars
            .AsNoTracking()
            .Where(x => x.IsActive)
            .ToListAsync(cancellationToken);

        return holidays.Any(holiday =>
            holiday.HolidayDate.Date == target ||
            (holiday.IsRecurringAnnually &&
             holiday.HolidayDate.Month == target.Month &&
             holiday.HolidayDate.Day == target.Day));
    }

    public static async Task<AttendanceSyncOutcome> SyncFromPunchesAsync(
        IApplicationDbContext db,
        Guid tenantId,
        Guid? actorId,
        DateTime now,
        Employee employee,
        DateTime date,
        AttendancePolicy? policy,
        bool overwriteExisting,
        string source,
        CancellationToken cancellationToken)
    {
        var day = date.Date;

        var punches = await db.AttendancePunches
            .AsNoTracking()
            .Where(p => p.EmployeeId == employee.Id &&
                        p.PunchTime >= day.AddDays(-1) &&
                        p.PunchTime < day.AddDays(2))
            .OrderBy(p => p.PunchTime)
            .ToListAsync(cancellationToken);

        var assignment = await db.EmployeeShiftAssignments
            .AsNoTracking()
            .Where(x => x.EmployeeId == employee.Id &&
                        x.IsActive &&
                        x.EffectiveFrom.Date <= day &&
                        (x.EffectiveTo == null || x.EffectiveTo.Value.Date >= day))
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);

        var shiftId = assignment?.ShiftId ?? employee.ShiftId;
        var shift = shiftId.HasValue
            ? await db.Shifts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == shiftId.Value, cancellationToken)
            : null;

        ShiftSchedule? schedule = null;
        if (assignment?.ShiftScheduleId is Guid scheduleId)
        {
            schedule = await db.ShiftSchedules.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == scheduleId, cancellationToken);
        }
        else if (shiftId.HasValue)
        {
            schedule = await db.ShiftSchedules
                .AsNoTracking()
                .Where(x => x.ShiftId == shiftId.Value &&
                            x.IsActive &&
                            x.EffectiveFrom.Date <= day &&
                            (x.EffectiveTo == null || x.EffectiveTo.Value.Date >= day))
                .OrderByDescending(x => x.EffectiveFrom)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var isWeeklyOff = await IsWeeklyOffAsync(db, day, cancellationToken);
        var isHoliday = await IsHolidayAsync(db, day, cancellationToken);

        var calculation = AttendanceCalculationEngine.Calculate(
            day, punches, shift, schedule, policy, isWeeklyOff, isHoliday);

        var record = await db.AttendanceRecords
            .FirstOrDefaultAsync(x => x.EmployeeId == employee.Id && x.AttendanceDate == day, cancellationToken);

        if (record is not null && !overwriteExisting)
        {
            return AttendanceSyncOutcome.Skipped;
        }

        if (record is null)
        {
            record = new AttendanceRecord
            {
                TenantId = tenantId,
                EmployeeId = employee.Id,
                AttendanceDate = day,
                CreationTime = now,
                CreatorId = actorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.AttendanceRecords.Add(record);
            Apply(record, calculation, source);
            return AttendanceSyncOutcome.Created;
        }

        Apply(record, calculation, source);
        record.LastModificationTime = now;
        record.LastModifierId = actorId;
        record.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        return AttendanceSyncOutcome.Updated;
    }

    public static async Task<AttendanceSyncOutcome> SyncManualAsync(
        IApplicationDbContext db,
        Guid tenantId,
        Guid? actorId,
        DateTime now,
        Employee employee,
        DateTime date,
        DateTime? checkIn,
        DateTime? checkOut,
        string status,
        string? remarks,
        AttendancePolicy? policy,
        CancellationToken cancellationToken)
    {
        var day = date.Date;
        AttendanceCalculationEngine.ComputeWork(checkIn, checkOut, policy, out var workMinutes, out var overtimeMinutes);

        var record = await db.AttendanceRecords
            .FirstOrDefaultAsync(x => x.EmployeeId == employee.Id && x.AttendanceDate == day, cancellationToken);

        if (record is null)
        {
            record = new AttendanceRecord
            {
                TenantId = tenantId,
                EmployeeId = employee.Id,
                AttendanceDate = day,
                CreationTime = now,
                CreatorId = actorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.AttendanceRecords.Add(record);
            record.CheckInTime = checkIn;
            record.CheckOutTime = checkOut;
            record.Status = status;
            record.WorkMinutes = workMinutes;
            record.OvertimeMinutes = overtimeMinutes;
            record.IsLate = false;
            record.IsEarlyOut = false;
            record.Source = AttendanceSourceValues.Import;
            record.Remarks = remarks;
            return AttendanceSyncOutcome.Created;
        }

        record.CheckInTime = checkIn;
        record.CheckOutTime = checkOut;
        record.Status = status;
        record.WorkMinutes = workMinutes;
        record.OvertimeMinutes = overtimeMinutes;
        record.IsLate = false;
        record.IsEarlyOut = false;
        record.Source = AttendanceSourceValues.Import;
        record.Remarks = remarks;
        record.LastModificationTime = now;
        record.LastModifierId = actorId;
        record.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        return AttendanceSyncOutcome.Updated;
    }

    private static void Apply(
        AttendanceRecord record,
        AttendanceCalculationResult calculation,
        string source)
    {
        record.CheckInTime = calculation.CheckInTime;
        record.CheckOutTime = calculation.CheckOutTime;
        record.Status = calculation.Status;
        record.WorkMinutes = calculation.WorkMinutes;
        record.OvertimeMinutes = calculation.OvertimeMinutes;
        record.IsLate = calculation.IsLate;
        record.IsEarlyOut = calculation.IsEarlyOut;
        record.Source = source;
    }
}
