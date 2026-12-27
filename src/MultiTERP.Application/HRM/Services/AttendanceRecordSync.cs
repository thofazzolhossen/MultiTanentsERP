using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Mappings;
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
        AttendanceTimingCatalog catalog,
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

        var timing = await AttendanceTimingResolver.ResolveForEmployeeAsync(
            db, employee, day, catalog, cancellationToken);
        var isWeeklyOff = await IsWeeklyOffAsync(db, day, cancellationToken);
        var isHoliday = await IsHolidayAsync(db, day, cancellationToken);

        var calculation = AttendanceCalculationEngine.Calculate(
            day, punches, timing, isWeeklyOff, isHoliday);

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
            record.ApplyOrganizationSnapshot(employee);
            Apply(record, calculation, source, timing);
            return AttendanceSyncOutcome.Created;
        }

        record.ApplyOrganizationSnapshot(employee, overwrite: false);
        Apply(record, calculation, source, timing);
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
        AttendanceTimingCatalog catalog,
        string source,
        CancellationToken cancellationToken)
    {
        var day = date.Date;
        var timing = await AttendanceTimingResolver.ResolveForEmployeeAsync(
            db, employee, day, catalog, cancellationToken);
        var evaluation = AttendanceCalculationEngine.EvaluateTimes(day, checkIn, checkOut, timing);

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
            record.WorkMinutes = evaluation.WorkMinutes;
            record.OvertimeMinutes = evaluation.OvertimeMinutes;
            record.IsLate = evaluation.IsLate;
            record.IsEarlyOut = evaluation.IsEarlyOut;
            record.Source = source;
            record.Remarks = remarks;
            record.ApplyOrganizationSnapshot(employee);
            record.ApplyShiftSnapshot(timing);
            return AttendanceSyncOutcome.Created;
        }

        record.ApplyOrganizationSnapshot(employee, overwrite: false);
        record.CheckInTime = checkIn;
        record.CheckOutTime = checkOut;
        record.Status = status;
        record.WorkMinutes = evaluation.WorkMinutes;
        record.OvertimeMinutes = evaluation.OvertimeMinutes;
        record.IsLate = evaluation.IsLate;
        record.IsEarlyOut = evaluation.IsEarlyOut;
        record.Source = source;
        record.Remarks = remarks;
        record.ApplyShiftSnapshot(timing);
        record.LastModificationTime = now;
        record.LastModifierId = actorId;
        record.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        return AttendanceSyncOutcome.Updated;
    }

    private static void Apply(
        AttendanceRecord record,
        AttendanceCalculationResult calculation,
        string source,
        AttendanceTimingRule timing)
    {
        record.CheckInTime = calculation.CheckInTime;
        record.CheckOutTime = calculation.CheckOutTime;
        record.Status = calculation.Status;
        record.WorkMinutes = calculation.WorkMinutes;
        record.OvertimeMinutes = calculation.OvertimeMinutes;
        record.IsLate = calculation.IsLate;
        record.IsEarlyOut = calculation.IsEarlyOut;
        record.Source = source;
        record.ApplyShiftSnapshot(timing);
    }
}
