using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class AttendanceMonitoringService : IAttendanceMonitoringService
{
    private static readonly string[] PresentStatuses =
    [
        AttendanceStatusValues.Present,
        AttendanceStatusValues.Late,
        AttendanceStatusValues.HalfDay
    ];

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public AttendanceMonitoringService(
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

    public async Task<AttendanceDashboardDto> GetDashboardAsync(
        DateTime? date,
        CancellationToken cancellationToken = default)
    {
        var day = ResolveDay(date);
        var activeEmployees = await _db.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Where(e => e.IsActive &&
                        e.JoinedOn.Date <= day &&
                        (e.TerminationDate == null || e.TerminationDate.Value.Date >= day))
            .ToListAsync(cancellationToken);

        var activeIds = activeEmployees.Select(e => e.Id).ToHashSet();
        var allRecords = await QueryRecords()
            .Where(r => r.AttendanceDate == day)
            .ToListAsync(cancellationToken);
        var records = activeEmployees.Count > 0
            ? allRecords.Where(r => activeIds.Contains(r.EmployeeId)).ToList()
            : allRecords;

        var recordByEmployee = records
            .GroupBy(r => r.EmployeeId)
            .ToDictionary(g => g.Key, g => g.First());

        var totalEmployees = activeEmployees.Count > 0
            ? activeEmployees.Count
            : records.Select(r => r.EmployeeId).Distinct().Count();
        var present = records.Count(r => PresentStatuses.Contains(r.Status));
        var absent = records.Count(r => r.Status == AttendanceStatusValues.Absent);
        var notMarked = activeEmployees.Count(e => !recordByEmployee.ContainsKey(e.Id));
        var late = records.Count(r => r.IsLate || r.Status == AttendanceStatusValues.Late);
        var earlyOut = records.Count(r => r.IsEarlyOut);
        var halfDay = records.Count(r => r.Status == AttendanceStatusValues.HalfDay);
        var missingPunch = records.Count(IsMissingPunch);
        var onLeave = records.Count(r => r.Status == AttendanceStatusValues.Leave);
        var outOfOffice = records.Count(r => r.Status == AttendanceStatusValues.OutOfOffice);
        var holiday = records.Count(r => r.Status == AttendanceStatusValues.Holiday);
        var weeklyOff = records.Count(r => r.Status == AttendanceStatusValues.WeeklyOff);
        var attendanceRate = totalEmployees == 0
            ? 0m
            : Math.Round((decimal)present / totalEmployees * 100m, 1);

        var departments = activeEmployees
            .GroupBy(e => string.IsNullOrWhiteSpace(e.Department?.Name)
                ? "Unassigned"
                : e.Department!.Name)
            .Select(group =>
            {
                var groupIds = group.Select(e => e.Id).ToHashSet();
                var deptRecords = records.Where(r => groupIds.Contains(r.EmployeeId)).ToList();
                var deptTotal = group.Count();
                var deptPresent = deptRecords.Count(r => PresentStatuses.Contains(r.Status));
                var deptAbsent = deptRecords.Count(r => r.Status == AttendanceStatusValues.Absent) +
                    group.Count(e => !recordByEmployee.ContainsKey(e.Id));
                var deptLate = deptRecords.Count(r => r.IsLate || r.Status == AttendanceStatusValues.Late);
                var deptLeave = deptRecords.Count(r => r.Status == AttendanceStatusValues.Leave);
                var deptMissing = deptRecords.Count(IsMissingPunch);
                var rate = deptTotal == 0
                    ? 0m
                    : Math.Round((decimal)deptPresent / deptTotal * 100m, 1);

                return new AttendanceDepartmentSummaryDto(
                    group.Key,
                    deptTotal,
                    deptPresent,
                    deptAbsent,
                    deptLate,
                    deptLeave,
                    deptMissing,
                    rate);
            })
            .OrderByDescending(x => x.TotalEmployees)
            .ThenBy(x => x.DepartmentName)
            .ToList();

        var statusBreakdown = records
            .GroupBy(r => r.Status)
            .Select(g => new AttendanceStatusBreakdownDto(g.Key, g.Count()))
            .OrderByDescending(x => x.Count)
            .ToList();

        if (notMarked > 0)
        {
            statusBreakdown.Add(new AttendanceStatusBreakdownDto("NotMarked", notMarked));
        }

        return new AttendanceDashboardDto(
            day,
            totalEmployees,
            present,
            absent,
            notMarked,
            late,
            earlyOut,
            halfDay,
            missingPunch,
            onLeave,
            outOfOffice,
            holiday,
            weeklyOff,
            attendanceRate,
            departments,
            statusBreakdown);
    }

    public async Task<AttendanceMonitoringTimingDto> GetTimingAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        // Treat resolved office clock values as wall-clock times, matching the
        // date/clock values shown across the attendance screens.
        var day = DateTime.SpecifyKind(ResolveDay(date), DateTimeKind.Unspecified);
        var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
        AttendanceTimingRule timing;

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            var employee = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == employeeId.Value, cancellationToken);
            timing = employee is not null
                ? await AttendanceTimingResolver.ResolveForEmployeeAsync(
                    _db, employee, day, catalog, cancellationToken)
                : catalog.Resolve(day, null, null);
        }
        else
        {
            timing = catalog.Resolve(day, null, null);
        }

        var graceMinutes = Math.Max(0, timing.LateGraceMinutes);
        var earlyGraceMinutes = Math.Max(0, timing.EarlyGraceMinutes);

        return new AttendanceMonitoringTimingDto(
            day,
            timing.ShiftStart,
            timing.ShiftEnd,
            graceMinutes,
            timing.ShiftStart?.AddMinutes(graceMinutes),
            earlyGraceMinutes,
            timing.ShiftEnd?.AddMinutes(-earlyGraceMinutes),
            timing.TimingSource);
    }

    public async Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetPresentAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var day = ResolveDay(date);
        var query = QueryRecords()
            .Where(x => x.AttendanceDate == day && PresentStatuses.Contains(x.Status));
        query = ApplyEmployeeFilter(query, employeeId);

        var rows = await query.ToListAsync(cancellationToken);
        return rows
            .OrderBy(x => x.Employee?.EmployeeNo)
            .Select(Map)
            .ToList();
    }

    public async Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetAbsentAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var day = ResolveDay(date);
        var recordQuery = QueryRecords()
            .Where(x => x.AttendanceDate == day && x.Status == AttendanceStatusValues.Absent);
        recordQuery = ApplyEmployeeFilter(recordQuery, employeeId);
        var absentRecords = await recordQuery.ToListAsync(cancellationToken);

        var noRecordQuery = _db.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.DesignationRecord)
            .Where(e => e.IsActive &&
                        e.JoinedOn.Date <= day &&
                        (e.TerminationDate == null || e.TerminationDate.Value.Date >= day) &&
                        !_db.AttendanceRecords.Any(r => r.EmployeeId == e.Id && r.AttendanceDate == day));
        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            noRecordQuery = noRecordQuery.Where(e => e.Id == employeeId.Value);
        }

        var noRecordEmployees = await noRecordQuery.ToListAsync(cancellationToken);
        return absentRecords
            .Select(Map)
            .Concat(noRecordEmployees.Select(e => MapNoRecord(e, day)))
            .OrderBy(x => x.EmployeeNo)
            .ToList();
    }

    public async Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetLateAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var day = ResolveDay(date);
        var query = QueryRecords()
            .Where(x => x.AttendanceDate == day &&
                        (x.IsLate || x.Status == AttendanceStatusValues.Late));
        query = ApplyEmployeeFilter(query, employeeId);

        var rows = await query.ToListAsync(cancellationToken);
        return rows
            .OrderBy(x => x.Employee?.EmployeeNo)
            .Select(Map)
            .ToList();
    }

    public async Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetEarlyOutAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var day = ResolveDay(date);
        var query = QueryRecords()
            .Where(x => x.AttendanceDate == day && x.IsEarlyOut);
        query = ApplyEmployeeFilter(query, employeeId);

        var rows = await query.ToListAsync(cancellationToken);
        return rows
            .OrderBy(x => x.Employee?.EmployeeNo)
            .Select(Map)
            .ToList();
    }

    public async Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetMissingPunchAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var day = ResolveDay(date);
        var excluded = new[]
        {
            AttendanceStatusValues.Absent,
            AttendanceStatusValues.Leave,
            AttendanceStatusValues.OutOfOffice,
            AttendanceStatusValues.Holiday,
            AttendanceStatusValues.WeeklyOff
        };

        var query = QueryRecords()
            .Where(x => x.AttendanceDate == day &&
                        (x.Status == AttendanceStatusValues.MissingCheckIn ||
                         x.Status == AttendanceStatusValues.MissingCheckOut ||
                         (!excluded.Contains(x.Status) &&
                          (!x.CheckInTime.HasValue || !x.CheckOutTime.HasValue))));
        query = ApplyEmployeeFilter(query, employeeId);

        var rows = await query.ToListAsync(cancellationToken);
        return rows
            .OrderBy(x => x.Employee?.EmployeeNo)
            .Select(Map)
            .ToList();
    }

    public async Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetOnLeaveAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var day = ResolveDay(date);
        var query = QueryRecords()
            .Where(x => x.AttendanceDate == day && x.Status == AttendanceStatusValues.Leave);
        query = ApplyEmployeeFilter(query, employeeId);

        var rows = await query.ToListAsync(cancellationToken);
        return rows
            .OrderBy(x => x.Employee?.EmployeeNo)
            .Select(Map)
            .ToList();
    }

    public async Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetOutOfOfficeAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var day = ResolveDay(date);
        var query = QueryRecords()
            .Where(x => x.AttendanceDate == day && x.Status == AttendanceStatusValues.OutOfOffice);
        query = ApplyEmployeeFilter(query, employeeId);

        var rows = await query.ToListAsync(cancellationToken);
        return rows
            .OrderBy(x => x.Employee?.EmployeeNo)
            .Select(Map)
            .ToList();
    }

    public async Task<AttendanceLiveSnapshotDto> GetLiveAsync(
        DateTime? date,
        CancellationToken cancellationToken = default)
    {
        var day = ResolveDay(date);
        var punches = await _db.AttendancePunches
            .AsNoTracking()
            .Include(p => p.Employee)
            .ThenInclude(e => e!.Department)
            .Include(p => p.Device)
            .Include(p => p.Location)
            .Where(p => p.PunchTime >= day && p.PunchTime < day.AddDays(1))
            .OrderBy(p => p.PunchTime)
            .ToListAsync(cancellationToken);

        var currentlyIn = punches
            .GroupBy(p => p.EmployeeId)
            .Count(group =>
            {
                var last = group.OrderBy(p => p.PunchTime).Last();
                return string.Equals(last.PunchType, "CheckIn", StringComparison.OrdinalIgnoreCase);
            });

        var records = await QueryRecords()
            .Where(x => x.AttendanceDate == day)
            .ToListAsync(cancellationToken);
        var presentToday = records.Count(r => PresentStatuses.Contains(r.Status));

        var recent = punches
            .OrderByDescending(p => p.PunchTime)
            .Take(200)
            .Select(p => new AttendanceLivePunchDto(
                p.Id,
                p.EmployeeId,
                p.Employee?.EmployeeNo ?? string.Empty,
                DailyAttendanceMappings.EmployeeFullName(p.Employee),
                p.Employee?.Department?.Name,
                p.PunchTime,
                p.PunchType,
                p.Source,
                p.Device?.Name,
                p.Location?.Name))
            .ToList();

        return new AttendanceLiveSnapshotDto(
            _clock.UtcNow,
            day,
            presentToday,
            currentlyIn,
            punches.Count,
            recent);
    }

    public async Task<EmployeeAttendanceHistoryDto> GetHistoryAsync(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var today = _clock.UtcNow.Date;
        var to = (toDate ?? today).Date;
        var from = (fromDate ?? to.AddDays(-30)).Date;
        if (from == default)
        {
            from = to.AddDays(-30);
        }

        if (to < from)
        {
            (from, to) = (to, from);
        }

        var query = QueryRecords()
            .Where(x => x.AttendanceDate >= from && x.AttendanceDate <= to);
        query = ApplyEmployeeFilter(query, employeeId);
        if (!string.IsNullOrWhiteSpace(status) &&
            AttendanceStatusValues.TryCanonicalize(status, out var canonicalStatus))
        {
            if (canonicalStatus == AttendanceStatusValues.Present)
            {
                query = query.Where(x => PresentStatuses.Contains(x.Status));
            }
            else if (canonicalStatus == AttendanceStatusValues.Late)
            {
                query = query.Where(x =>
                    x.IsLate || x.Status == AttendanceStatusValues.Late);
            }
            else
            {
                query = query.Where(x => x.Status == canonicalStatus);
            }
        }

        var rows = (await query.ToListAsync(cancellationToken))
            .OrderByDescending(x => x.AttendanceDate)
            .ThenByDescending(x => x.CheckInTime)
            .Select(Map)
            .ToList();

        string? employeeNo = null;
        string? employeeName = null;
        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            var employee = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == employeeId.Value, cancellationToken);
            if (employee is not null)
            {
                employeeNo = employee.EmployeeNo;
                employeeName = DailyAttendanceMappings.EmployeeFullName(employee);
            }
        }

        var presentDays = rows.Count(r => PresentStatuses.Contains(r.Status));
        var absentDays = rows.Count(r => r.Status == AttendanceStatusValues.Absent);
        var lateDays = rows.Count(r => r.IsLate || r.Status == AttendanceStatusValues.Late);
        var halfDays = rows.Count(r => r.Status == AttendanceStatusValues.HalfDay);
        var leaveDays = rows.Count(r => r.Status == AttendanceStatusValues.Leave);
        var missingPunchDays = rows.Count(r =>
            r.Status is AttendanceStatusValues.MissingCheckIn or AttendanceStatusValues.MissingCheckOut ||
            (r.Status is not (AttendanceStatusValues.Absent or AttendanceStatusValues.Leave or
                AttendanceStatusValues.OutOfOffice or AttendanceStatusValues.Holiday or
                AttendanceStatusValues.WeeklyOff) &&
             (!r.CheckInTime.HasValue || !r.CheckOutTime.HasValue)));
        var totalWorkMinutes = rows.Sum(r => r.WorkMinutes);

        return new EmployeeAttendanceHistoryDto(
            employeeId is Guid id && id != Guid.Empty ? id : null,
            employeeNo,
            employeeName,
            from,
            to,
            rows.Count,
            presentDays,
            absentDays,
            lateDays,
            halfDays,
            leaveDays,
            missingPunchDays,
            totalWorkMinutes,
            rows);
    }

    private DateTime ResolveDay(DateTime? date)
    {
        var today = _clock.UtcNow.Date;
        if (!date.HasValue || date.Value.Date == default)
        {
            return today;
        }

        return date.Value.Date;
    }

    private static IQueryable<AttendanceRecord> ApplyEmployeeFilter(
        IQueryable<AttendanceRecord> query,
        Guid? employeeId) =>
        employeeId.HasValue && employeeId.Value != Guid.Empty
            ? query.Where(x => x.EmployeeId == employeeId.Value)
            : query;

    private IQueryable<AttendanceRecord> QueryRecords() =>
        _db.AttendanceRecords
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(e => e!.Department)
            .Include(x => x.Employee)
            .ThenInclude(e => e!.DesignationRecord)
            .AsQueryable();

    private static AttendanceMonitoringRowDto Map(AttendanceRecord entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            DailyAttendanceMappings.EmployeeFullName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.Employee?.DesignationRecord?.Name ?? entity.Employee?.Designation,
            entity.AttendanceDate,
            entity.CheckInTime,
            entity.CheckOutTime,
            entity.Status,
            entity.WorkMinutes,
            entity.OvertimeMinutes,
            entity.IsLate,
            entity.IsEarlyOut,
            entity.Source,
            entity.Remarks);

    private static AttendanceMonitoringRowDto MapNoRecord(Employee employee, DateTime day) =>
        new(
            null,
            employee.Id,
            employee.EmployeeNo,
            DailyAttendanceMappings.EmployeeFullName(employee),
            employee.Department?.Name,
            employee.DesignationRecord?.Name ?? employee.Designation,
            day,
            null,
            null,
            AttendanceStatusValues.Absent,
            0,
            0,
            false,
            false,
            "None",
            "No attendance record");

    private static bool IsMissingPunch(AttendanceRecord record)
    {
        if (record.Status is AttendanceStatusValues.MissingCheckIn or AttendanceStatusValues.MissingCheckOut)
        {
            return true;
        }

        if (record.Status is AttendanceStatusValues.Absent or AttendanceStatusValues.Leave or
            AttendanceStatusValues.OutOfOffice or AttendanceStatusValues.Holiday or
            AttendanceStatusValues.WeeklyOff)
        {
            return false;
        }

        return !record.CheckInTime.HasValue || !record.CheckOutTime.HasValue;
    }
}
