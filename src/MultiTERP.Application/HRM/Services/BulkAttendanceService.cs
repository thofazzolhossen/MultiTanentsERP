using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class BulkAttendanceService : IBulkAttendanceService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public BulkAttendanceService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<BulkAttendanceResultDto> ProcessAsync(
        BulkAttendanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var from = request.FromDate.Date;
        var to = request.ToDate.Date;

        if (from == default || to == default)
        {
            throw new ValidationAppException("Select the from and to dates.");
        }

        if (to < from)
        {
            throw new ValidationAppException("The to date cannot be before the from date.");
        }

        if ((to - from).TotalDays > 366)
        {
            throw new ValidationAppException("Process at most 366 days at a time.");
        }

        var employeesQuery = _db.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Where(e => e.IsActive);

        if (request.EmployeeId.HasValue && request.EmployeeId.Value != Guid.Empty)
        {
            employeesQuery = employeesQuery.Where(e => e.Id == request.EmployeeId.Value);
        }

        var employees = await employeesQuery
            .OrderBy(e => e.EmployeeNo)
            .ToListAsync(cancellationToken);

        if (employees.Count == 0)
        {
            throw new ValidationAppException("No active employees were found to process.");
        }

        var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
        var now = _clock.UtcNow;
        var tenantId = _currentUser.TenantId ?? Guid.Empty;
        var actorId = _currentUser.UserId;
        var employeeIds = employees.Select(e => e.Id).ToList();

        var punches = await _db.AttendancePunches
            .AsNoTracking()
            .Where(p => employeeIds.Contains(p.EmployeeId) &&
                        p.PunchTime >= from.AddDays(-1) &&
                        p.PunchTime < to.AddDays(2))
            .OrderBy(p => p.PunchTime)
            .ToListAsync(cancellationToken);
        var punchesByEmployee = punches
            .GroupBy(p => p.EmployeeId)
            .ToDictionary(group => group.Key, group => group.ToList());

        var existingRecords = await _db.AttendanceRecords
            .Where(x => employeeIds.Contains(x.EmployeeId) &&
                        x.AttendanceDate >= from &&
                        x.AttendanceDate <= to)
            .ToListAsync(cancellationToken);
        var recordsByKey = existingRecords
            .GroupBy(x => (x.EmployeeId, x.AttendanceDate.Date))
            .ToDictionary(group => group.Key, group => group.First());

        var assignments = await _db.EmployeeShiftAssignments
            .AsNoTracking()
            .Where(x => employeeIds.Contains(x.EmployeeId) &&
                        x.IsActive &&
                        x.EffectiveFrom.Date <= to &&
                        (x.EffectiveTo == null || x.EffectiveTo.Value.Date >= from))
            .ToListAsync(cancellationToken);

        var shiftIds = employees
            .Where(e => e.ShiftId.HasValue)
            .Select(e => e.ShiftId!.Value)
            .Concat(assignments.Select(a => a.ShiftId))
            .Distinct()
            .ToList();

        var shifts = await _db.Shifts
            .AsNoTracking()
            .Where(x => shiftIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        var schedules = await _db.ShiftSchedules
            .AsNoTracking()
            .Where(x => x.IsActive)
            .ToListAsync(cancellationToken);

        var weeklyOffs = await _db.WeeklyOffSetups
            .AsNoTracking()
            .Where(x => x.IsActive)
            .ToListAsync(cancellationToken);

        var holidays = await _db.HolidayCalendars
            .AsNoTracking()
            .Where(x => x.IsActive)
            .ToListAsync(cancellationToken);

        var created = 0;
        var updated = 0;
        var skipped = 0;
        var processed = 0;
        var days = (int)(to - from).TotalDays + 1;

        foreach (var employee in employees)
        {
            var employeePunches = punchesByEmployee.TryGetValue(employee.Id, out var list)
                ? list
                : new List<AttendancePunch>();
            var employeeAssignments = assignments
                .Where(a => a.EmployeeId == employee.Id)
                .OrderByDescending(a => a.EffectiveFrom)
                .ToList();

            for (var date = from; date <= to; date = date.AddDays(1))
            {
                if (employee.JoinedOn.Date > date ||
                    (employee.TerminationDate.HasValue && employee.TerminationDate.Value.Date < date))
                {
                    skipped++;
                    continue;
                }

                var key = (employee.Id, date.Date);
                recordsByKey.TryGetValue(key, out var record);

                if (record is not null && !request.OverwriteExisting)
                {
                    skipped++;
                    continue;
                }

                var assignment = employeeAssignments.FirstOrDefault(a =>
                    a.EffectiveFrom.Date <= date &&
                    (!a.EffectiveTo.HasValue || a.EffectiveTo.Value.Date >= date));

                var shiftId = assignment?.ShiftId ?? employee.ShiftId;
                var shift = shiftId.HasValue
                    ? shifts.FirstOrDefault(s => s.Id == shiftId.Value)
                    : null;

                ShiftSchedule? schedule = null;
                if (assignment?.ShiftScheduleId is Guid scheduleId)
                {
                    schedule = schedules.FirstOrDefault(s => s.Id == scheduleId);
                }
                else if (shiftId.HasValue)
                {
                    schedule = schedules
                        .Where(s => s.ShiftId == shiftId.Value &&
                                    s.EffectiveFrom.Date <= date &&
                                    (s.EffectiveTo == null || s.EffectiveTo.Value.Date >= date))
                        .OrderByDescending(s => s.EffectiveFrom)
                        .FirstOrDefault();
                }

                var dayPunches = employeePunches
                    .Where(p => p.PunchTime >= date.AddDays(-1) && p.PunchTime < date.AddDays(2))
                    .ToList();

                var dayName = date.DayOfWeek.ToString();
                var isWeeklyOff = weeklyOffs.Any(off => off.DaysCsv
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Any(day => string.Equals(day, dayName, StringComparison.OrdinalIgnoreCase)));
                var isHoliday = holidays.Any(holiday =>
                    holiday.HolidayDate.Date == date ||
                    (holiday.IsRecurringAnnually &&
                     holiday.HolidayDate.Month == date.Month &&
                     holiday.HolidayDate.Day == date.Day));

                var timing = catalog.ResolveForShift(date, shift, schedule);
                var calculation = AttendanceCalculationEngine.Calculate(
                    date, dayPunches, timing, isWeeklyOff, isHoliday);

                processed++;

                if (record is null)
                {
                    record = new AttendanceRecord
                    {
                        TenantId = tenantId,
                        EmployeeId = employee.Id,
                        AttendanceDate = date,
                        CreationTime = now,
                        CreatorId = actorId,
                        ConcurrencyStamp = Guid.NewGuid().ToString("N")
                    };
                    _db.AttendanceRecords.Add(record);
                    record.ApplyOrganizationSnapshot(employee);
                    created++;
                }
                else
                {
                    record.ApplyOrganizationSnapshot(employee, overwrite: false);
                    record.LastModificationTime = now;
                    record.LastModifierId = actorId;
                    record.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                    updated++;
                }

                record.CheckInTime = calculation.CheckInTime;
                record.CheckOutTime = calculation.CheckOutTime;
                record.Status = calculation.Status;
                record.WorkMinutes = calculation.WorkMinutes;
                record.OvertimeMinutes = calculation.OvertimeMinutes;
                record.IsLate = calculation.IsLate;
                record.IsEarlyOut = calculation.IsEarlyOut;
                record.Source = AttendanceSourceValues.Bulk;
                record.ApplyShiftSnapshot(timing);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        var message =
            $"Processed {processed} attendance row{(processed == 1 ? string.Empty : "s")}: " +
            $"{created} created, {updated} updated, {skipped} skipped.";

        return new BulkAttendanceResultDto(
            employees.Count, days, created, updated, skipped, message);
    }
}
