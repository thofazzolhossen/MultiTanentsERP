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

    public async Task<DateTime> GetDefaultDateAsync(CancellationToken cancellationToken = default)
    {
        var latest = await _db.AttendanceRecords
            .AsNoTracking()
            .OrderByDescending(x => x.LastModificationTime ?? x.CreationTime)
            .ThenByDescending(x => x.CreationTime)
            .Select(x => (DateTime?)x.AttendanceDate)
            .FirstOrDefaultAsync(cancellationToken);

        return latest?.Date ?? ResolveDay(null);
    }

    public Task<AttendanceDashboardDto> GetDashboardAsync(
        DateTime? date,
        CancellationToken cancellationToken = default) =>
        GetDashboardAsync(
            new AttendanceMonitoringFilterRequest { Date = date },
            cancellationToken);

    public async Task<AttendanceDashboardDto> GetDashboardAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        filter ??= new AttendanceMonitoringFilterRequest();
        var (from, to) = ResolveDailyRange(filter);

        var activeQuery = _db.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Where(e => e.JoinedOn.Date <= to &&
                        (e.TerminationDate == null || e.TerminationDate.Value.Date >= from));
        activeQuery = ApplyEmployeeFilter(activeQuery, filter);
        var activeEmployees = await activeQuery.ToListAsync(cancellationToken);

        var activeIds = activeEmployees.Select(e => e.Id).ToHashSet();
        var allRecords = await ApplyRecordFilter(
                QueryRecords().Where(r => r.AttendanceDate >= from && r.AttendanceDate <= to),
                filter)
            .ToListAsync(cancellationToken);
        var records = activeEmployees.Count > 0
            ? allRecords.Where(r => activeIds.Contains(r.EmployeeId)).ToList()
            : allRecords;

        var recordsByEmployeeDate = records
            .GroupBy(r => (r.EmployeeId, r.AttendanceDate.Date))
            .ToDictionary(g => g.Key, g => g.ToList());

        var totalEmployees = activeEmployees.Count > 0
            ? activeEmployees.Select(e => e.Id).Distinct().Count()
            : records.Select(r => r.EmployeeId).Distinct().Count();

        var present = 0;
        var absent = 0;
        var notMarked = 0;
        var late = 0;
        var earlyOut = 0;
        var halfDay = 0;
        var missingPunch = 0;
        var onLeave = 0;
        var outOfOffice = 0;
        var holiday = 0;
        var weeklyOff = 0;
        var totalEmployeeDays = 0;
        var statusCounts = new Dictionary<string, int>();
        var departments = new Dictionary<string, DepartmentAccumulator>();

        if (activeEmployees.Count > 0)
        {
            for (var day = from; day <= to; day = day.AddDays(1))
            {
                var dayEmployees = activeEmployees
                    .Where(e => e.JoinedOn.Date <= day &&
                                (e.TerminationDate == null ||
                                 e.TerminationDate.Value.Date >= day))
                    .ToList();
                totalEmployeeDays += dayEmployees.Count;

                foreach (var employee in dayEmployees)
                {
                    var departmentName = string.IsNullOrWhiteSpace(employee.Department?.Name)
                        ? "Unassigned"
                        : employee.Department!.Name;
                    if (!departments.TryGetValue(departmentName, out var department))
                    {
                        department = new DepartmentAccumulator(departmentName);
                        departments.Add(departmentName, department);
                    }

                    department.EmployeeIds.Add(employee.Id);
                    department.EmployeeDays++;

                    if (!recordsByEmployeeDate.TryGetValue((employee.Id, day), out var dayRecords) ||
                        dayRecords.Count == 0)
                    {
                        notMarked++;
                        department.Absent++;
                        continue;
                    }

                    foreach (var record in dayRecords)
                    {
                        statusCounts[record.Status] = statusCounts.GetValueOrDefault(record.Status) + 1;

                        if (PresentStatuses.Contains(record.Status))
                        {
                            present++;
                            department.Present++;
                        }

                        if (record.Status == AttendanceStatusValues.Absent)
                        {
                            absent++;
                            department.Absent++;
                        }

                        if (record.IsLate || record.Status == AttendanceStatusValues.Late)
                        {
                            late++;
                            department.Late++;
                        }

                        if (record.IsEarlyOut)
                        {
                            earlyOut++;
                        }

                        if (record.Status == AttendanceStatusValues.HalfDay)
                        {
                            halfDay++;
                        }

                        if (IsMissingPunch(record))
                        {
                            missingPunch++;
                            department.MissingPunch++;
                        }

                        if (record.Status == AttendanceStatusValues.Leave)
                        {
                            onLeave++;
                            department.OnLeave++;
                        }

                        if (record.Status == AttendanceStatusValues.OutOfOffice)
                        {
                            outOfOffice++;
                        }

                        if (record.Status == AttendanceStatusValues.Holiday)
                        {
                            holiday++;
                        }

                        if (record.Status == AttendanceStatusValues.WeeklyOff)
                        {
                            weeklyOff++;
                        }
                    }
                }
            }
        }
        else
        {
            totalEmployeeDays = totalEmployees;
            foreach (var record in records)
            {
                statusCounts[record.Status] = statusCounts.GetValueOrDefault(record.Status) + 1;
                if (PresentStatuses.Contains(record.Status))
                {
                    present++;
                }

                if (record.Status == AttendanceStatusValues.Absent)
                {
                    absent++;
                }

                if (record.IsLate || record.Status == AttendanceStatusValues.Late)
                {
                    late++;
                }

                if (record.IsEarlyOut)
                {
                    earlyOut++;
                }

                if (record.Status == AttendanceStatusValues.HalfDay)
                {
                    halfDay++;
                }

                if (IsMissingPunch(record))
                {
                    missingPunch++;
                }

                if (record.Status == AttendanceStatusValues.Leave)
                {
                    onLeave++;
                }

                if (record.Status == AttendanceStatusValues.OutOfOffice)
                {
                    outOfOffice++;
                }

                if (record.Status == AttendanceStatusValues.Holiday)
                {
                    holiday++;
                }

                if (record.Status == AttendanceStatusValues.WeeklyOff)
                {
                    weeklyOff++;
                }
            }
        }

        var attendanceRate = totalEmployeeDays == 0
            ? 0m
            : Math.Round((decimal)present / totalEmployeeDays * 100m, 1);

        var departmentSummaries = departments.Values
            .Select(department =>
            {
                var rate = department.EmployeeDays == 0
                    ? 0m
                    : Math.Round((decimal)department.Present / department.EmployeeDays * 100m, 1);
                return new AttendanceDepartmentSummaryDto(
                    department.Name,
                    department.EmployeeIds.Count,
                    department.Present,
                    department.Absent,
                    department.Late,
                    department.OnLeave,
                    department.MissingPunch,
                    rate);
            })
            .OrderByDescending(x => x.TotalEmployees)
            .ThenBy(x => x.DepartmentName)
            .ToList();

        var statusBreakdown = statusCounts
            .Select(item => new AttendanceStatusBreakdownDto(item.Key, item.Value))
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Status)
            .ToList();

        if (notMarked > 0)
        {
            statusBreakdown.Add(new AttendanceStatusBreakdownDto("NotMarked", notMarked));
        }

        return new AttendanceDashboardDto(
            to,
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
            departmentSummaries,
            statusBreakdown)
        {
            FromDate = from,
            ToDate = to
        };
    }

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetPresentAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default) =>
        GetPresentAsync(
            new AttendanceMonitoringFilterRequest { Date = date, EmployeeId = employeeId },
            cancellationToken);

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetPresentAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default) =>
        QueryRowsAsync(
            filter,
            query => query.Where(x => PresentStatuses.Contains(x.Status)),
            cancellationToken);

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetAbsentAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default) =>
        GetAbsentAsync(
            new AttendanceMonitoringFilterRequest { Date = date, EmployeeId = employeeId },
            cancellationToken);

    public async Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetAbsentAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        filter ??= new AttendanceMonitoringFilterRequest();
        var (from, to) = ResolveDailyRange(filter);

        var recordQuery = QueryRecords()
            .Where(x => x.AttendanceDate >= from &&
                        x.AttendanceDate <= to &&
                        x.Status == AttendanceStatusValues.Absent);
        recordQuery = ApplyRecordFilter(recordQuery, filter);
        var absentRecords = await recordQuery.ToListAsync(cancellationToken);

        var employeeQuery = _db.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.DesignationRecord)
            .Where(e => e.JoinedOn.Date <= to &&
                        (e.TerminationDate == null || e.TerminationDate.Value.Date >= from));
        employeeQuery = ApplyEmployeeFilter(employeeQuery, filter);
        var employees = await employeeQuery.ToListAsync(cancellationToken);

        var existingKeys = new HashSet<(Guid EmployeeId, DateTime Day)>();
        var existingRows = await _db.AttendanceRecords
            .AsNoTracking()
            .Where(r => r.AttendanceDate >= from && r.AttendanceDate <= to)
            .Select(r => new { r.EmployeeId, r.AttendanceDate })
            .ToListAsync(cancellationToken);
        foreach (var row in existingRows)
        {
            existingKeys.Add((row.EmployeeId, row.AttendanceDate.Date));
        }

        var noRecordRows = new List<AttendanceMonitoringRowDto>();
        foreach (var employee in employees)
        {
            var start = employee.JoinedOn.Date > from ? employee.JoinedOn.Date : from;
            var end = employee.TerminationDate.HasValue && employee.TerminationDate.Value.Date < to
                ? employee.TerminationDate.Value.Date
                : to;
            for (var day = start; day <= end; day = day.AddDays(1))
            {
                if (!existingKeys.Contains((employee.Id, day)))
                {
                    noRecordRows.Add(MapNoRecord(employee, day));
                }
            }
        }

        return absentRecords
            .Select(Map)
            .Concat(noRecordRows)
            .OrderBy(x => x.EmployeeNo)
            .ThenBy(x => x.AttendanceDate)
            .ToList();
    }

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetLateAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default) =>
        GetLateAsync(
            new AttendanceMonitoringFilterRequest { Date = date, EmployeeId = employeeId },
            cancellationToken);

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetLateAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default) =>
        QueryRowsAsync(
            filter,
            query => query.Where(x =>
                x.IsLate || x.Status == AttendanceStatusValues.Late),
            cancellationToken);

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetEarlyOutAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default) =>
        GetEarlyOutAsync(
            new AttendanceMonitoringFilterRequest { Date = date, EmployeeId = employeeId },
            cancellationToken);

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetEarlyOutAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default) =>
        QueryRowsAsync(
            filter,
            query => query.Where(x => x.IsEarlyOut),
            cancellationToken);

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetMissingPunchAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default) =>
        GetMissingPunchAsync(
            new AttendanceMonitoringFilterRequest { Date = date, EmployeeId = employeeId },
            cancellationToken);

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetMissingPunchAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var excluded = new[]
        {
            AttendanceStatusValues.Absent,
            AttendanceStatusValues.Leave,
            AttendanceStatusValues.OutOfOffice,
            AttendanceStatusValues.Holiday,
            AttendanceStatusValues.WeeklyOff
        };

        return QueryRowsAsync(
            filter,
            query => query.Where(x =>
                x.Status == AttendanceStatusValues.MissingCheckIn ||
                x.Status == AttendanceStatusValues.MissingCheckOut ||
                (!excluded.Contains(x.Status) &&
                 (!x.CheckInTime.HasValue || !x.CheckOutTime.HasValue))),
            cancellationToken);
    }

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetOnLeaveAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default) =>
        GetOnLeaveAsync(
            new AttendanceMonitoringFilterRequest { Date = date, EmployeeId = employeeId },
            cancellationToken);

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetOnLeaveAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default) =>
        QueryRowsAsync(
            filter,
            query => query.Where(x => x.Status == AttendanceStatusValues.Leave),
            cancellationToken);

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetOutOfOfficeAsync(
        DateTime? date,
        Guid? employeeId,
        CancellationToken cancellationToken = default) =>
        GetOutOfOfficeAsync(
            new AttendanceMonitoringFilterRequest { Date = date, EmployeeId = employeeId },
            cancellationToken);

    public Task<IReadOnlyList<AttendanceMonitoringRowDto>> GetOutOfOfficeAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default) =>
        QueryRowsAsync(
            filter,
            query => query.Where(x => x.Status == AttendanceStatusValues.OutOfOffice),
            cancellationToken);

    public Task<AttendanceLiveSnapshotDto> GetLiveAsync(
        DateTime? date,
        CancellationToken cancellationToken = default) =>
        GetLiveAsync(
            new AttendanceMonitoringFilterRequest { Date = date },
            cancellationToken);

    public async Task<AttendanceLiveSnapshotDto> GetLiveAsync(
        AttendanceMonitoringFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        filter ??= new AttendanceMonitoringFilterRequest();
        var (from, to) = ResolveDailyRange(filter);
        var endExclusive = to.AddDays(1);

        var punchQuery = _db.AttendancePunches
            .AsNoTracking()
            .Include(p => p.Employee)
            .ThenInclude(e => e!.Department)
            .Include(p => p.Device)
            .Include(p => p.Location)
            .Where(p => p.PunchTime >= from && p.PunchTime < endExclusive);
        punchQuery = ApplyPunchFilter(punchQuery, filter);

        var punches = await punchQuery
            .OrderBy(p => p.PunchTime)
            .ToListAsync(cancellationToken);

        var currentlyIn = punches
            .GroupBy(p => p.EmployeeId)
            .Count(group =>
            {
                var last = group.OrderBy(p => p.PunchTime).Last();
                return string.Equals(last.PunchType, "CheckIn", StringComparison.OrdinalIgnoreCase);
            });

        var recordQuery = ApplyRecordFilter(
            QueryRecords().Where(x => x.AttendanceDate >= from && x.AttendanceDate <= to),
            filter);
        var records = await recordQuery.ToListAsync(cancellationToken);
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
            to,
            presentToday,
            currentlyIn,
            punches.Count,
            recent)
        {
            FromDate = from,
            ToDate = to
        };
    }

    public Task<EmployeeAttendanceHistoryDto> GetHistoryAsync(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        string? status,
        CancellationToken cancellationToken = default) =>
        GetHistoryAsync(
            new AttendanceMonitoringFilterRequest
            {
                EmployeeId = employeeId,
                FromDate = fromDate,
                ToDate = toDate
            },
            status,
            cancellationToken);

    public async Task<EmployeeAttendanceHistoryDto> GetHistoryAsync(
        AttendanceMonitoringFilterRequest filter,
        string? status,
        CancellationToken cancellationToken = default)
    {
        filter ??= new AttendanceMonitoringFilterRequest();
        var (from, to) = ResolveHistoryRange(filter);

        var query = QueryRecords()
            .Where(x => x.AttendanceDate >= from && x.AttendanceDate <= to);
        query = ApplyRecordFilter(query, filter);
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

        var employeeIds = EffectiveEmployeeIds(filter);
        Guid? singleEmployeeId = employeeIds.Length == 1 ? employeeIds[0] : null;
        string? employeeNo = null;
        string? employeeName = null;
        if (singleEmployeeId is Guid id)
        {
            var employee = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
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
            singleEmployeeId,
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

    private async Task<IReadOnlyList<AttendanceMonitoringRowDto>> QueryRowsAsync(
        AttendanceMonitoringFilterRequest filter,
        Func<IQueryable<AttendanceRecord>, IQueryable<AttendanceRecord>> criteria,
        CancellationToken cancellationToken)
    {
        filter ??= new AttendanceMonitoringFilterRequest();
        var (from, to) = ResolveDailyRange(filter);
        var query = QueryRecords()
            .Where(x => x.AttendanceDate >= from && x.AttendanceDate <= to);
        query = criteria(query);
        query = ApplyRecordFilter(query, filter);

        var rows = await query.ToListAsync(cancellationToken);
        return rows
            .OrderByDescending(x => x.AttendanceDate)
            .ThenBy(x => x.Employee?.EmployeeNo)
            .Select(Map)
            .ToList();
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

    private (DateTime From, DateTime To) ResolveDailyRange(AttendanceMonitoringFilterRequest filter)
    {
        if (filter.FromDate.HasValue || filter.ToDate.HasValue)
        {
            var from = (filter.FromDate ?? filter.ToDate ?? ResolveDay(null)).Date;
            var to = (filter.ToDate ?? filter.FromDate ?? ResolveDay(null)).Date;
            if (to < from)
            {
                (from, to) = (to, from);
            }

            return (from, to);
        }

        var day = ResolveDay(filter.Date);
        return (day, day);
    }

    private (DateTime From, DateTime To) ResolveHistoryRange(AttendanceMonitoringFilterRequest filter)
    {
        if (!filter.FromDate.HasValue && !filter.ToDate.HasValue && !filter.Date.HasValue)
        {
            var defaultTo = ResolveDay(null);
            return (defaultTo.AddDays(-30), defaultTo);
        }

        var today = ResolveDay(null);
        DateTime to;
        if (filter.ToDate.HasValue)
        {
            to = filter.ToDate.Value.Date;
        }
        else if (filter.Date.HasValue)
        {
            to = filter.Date.Value.Date;
        }
        else
        {
            to = today;
        }

        DateTime from;
        if (filter.FromDate.HasValue)
        {
            from = filter.FromDate.Value.Date;
        }
        else if (filter.Date.HasValue && !filter.ToDate.HasValue)
        {
            from = filter.Date.Value.Date;
        }
        else
        {
            from = to.AddDays(-30);
        }

        if (from == default)
        {
            from = to.AddDays(-30);
        }

        if (to < from)
        {
            (from, to) = (to, from);
        }

        return (from, to);
    }

    private static Guid[] CleanIds(IEnumerable<Guid>? ids) =>
        (ids ?? [])
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();

    private static Guid[] EffectiveEmployeeIds(AttendanceMonitoringFilterRequest filter)
    {
        var ids = CleanIds(filter.EmployeeIds);
        if (ids.Length == 0 &&
            filter.EmployeeId.HasValue &&
            filter.EmployeeId.Value != Guid.Empty)
        {
            return [filter.EmployeeId.Value];
        }

        return ids;
    }

    private static IQueryable<AttendanceRecord> ApplyRecordFilter(
        IQueryable<AttendanceRecord> query,
        AttendanceMonitoringFilterRequest filter)
    {
        var employeeIds = EffectiveEmployeeIds(filter);
        if (employeeIds.Length > 0)
        {
            query = query.Where(x => employeeIds.Contains(x.EmployeeId));
        }

        var branchIds = CleanIds(filter.BranchIds);
        if (branchIds.Length > 0)
        {
            query = query.Where(x =>
                x.Employee != null &&
                x.Employee.BranchId.HasValue &&
                branchIds.Contains(x.Employee.BranchId.Value));
        }

        var departmentIds = CleanIds(filter.DepartmentIds);
        if (departmentIds.Length > 0)
        {
            query = query.Where(x =>
                x.Employee != null &&
                x.Employee.DepartmentId.HasValue &&
                departmentIds.Contains(x.Employee.DepartmentId.Value));
        }

        var sectionIds = CleanIds(filter.SectionIds);
        if (sectionIds.Length > 0)
        {
            query = query.Where(x =>
                x.Employee != null &&
                x.Employee.SectionId.HasValue &&
                sectionIds.Contains(x.Employee.SectionId.Value));
        }

        return query;
    }

    private static IQueryable<Employee> ApplyEmployeeFilter(
        IQueryable<Employee> query,
        AttendanceMonitoringFilterRequest filter)
    {
        var employeeIds = EffectiveEmployeeIds(filter);
        if (employeeIds.Length > 0)
        {
            query = query.Where(e => employeeIds.Contains(e.Id));
        }

        var branchIds = CleanIds(filter.BranchIds);
        if (branchIds.Length > 0)
        {
            query = query.Where(e =>
                e.BranchId.HasValue && branchIds.Contains(e.BranchId.Value));
        }

        var departmentIds = CleanIds(filter.DepartmentIds);
        if (departmentIds.Length > 0)
        {
            query = query.Where(e =>
                e.DepartmentId.HasValue && departmentIds.Contains(e.DepartmentId.Value));
        }

        var sectionIds = CleanIds(filter.SectionIds);
        if (sectionIds.Length > 0)
        {
            query = query.Where(e =>
                e.SectionId.HasValue && sectionIds.Contains(e.SectionId.Value));
        }

        return query;
    }

    private static IQueryable<AttendancePunch> ApplyPunchFilter(
        IQueryable<AttendancePunch> query,
        AttendanceMonitoringFilterRequest filter)
    {
        var employeeIds = EffectiveEmployeeIds(filter);
        if (employeeIds.Length > 0)
        {
            query = query.Where(p => employeeIds.Contains(p.EmployeeId));
        }

        var branchIds = CleanIds(filter.BranchIds);
        if (branchIds.Length > 0)
        {
            query = query.Where(p =>
                p.Employee != null &&
                p.Employee.BranchId.HasValue &&
                branchIds.Contains(p.Employee.BranchId.Value));
        }

        var departmentIds = CleanIds(filter.DepartmentIds);
        if (departmentIds.Length > 0)
        {
            query = query.Where(p =>
                p.Employee != null &&
                p.Employee.DepartmentId.HasValue &&
                departmentIds.Contains(p.Employee.DepartmentId.Value));
        }

        var sectionIds = CleanIds(filter.SectionIds);
        if (sectionIds.Length > 0)
        {
            query = query.Where(p =>
                p.Employee != null &&
                p.Employee.SectionId.HasValue &&
                sectionIds.Contains(p.Employee.SectionId.Value));
        }

        return query;
    }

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

    private sealed class DepartmentAccumulator
    {
        public DepartmentAccumulator(string name)
        {
            Name = name;
        }

        public string Name { get; }
        public HashSet<Guid> EmployeeIds { get; } = [];
        public int EmployeeDays { get; set; }
        public int Present { get; set; }
        public int Absent { get; set; }
        public int Late { get; set; }
        public int OnLeave { get; set; }
        public int MissingPunch { get; set; }
    }
}
