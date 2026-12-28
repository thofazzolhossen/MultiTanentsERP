using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Services;

public sealed partial class HrmAnalyticsReportService
{
    private static readonly string[] PresentDayStatuses =
    [
        AttendanceStatusValues.Present,
        AttendanceStatusValues.Late,
        AttendanceStatusValues.HalfDay
    ];

    private static readonly string[] LeaveDayStatuses =
    [
        AttendanceStatusValues.Leave,
        AttendanceStatusValues.OutOfOffice
    ];

    private static (DateTime From, DateTime To) ResolveDateRange(
        DateTime? fromDate,
        DateTime? toDate,
        DateTime defaultFrom,
        DateTime defaultTo)
    {
        var from = (fromDate ?? defaultFrom).Date;
        var to = (toDate ?? defaultTo).Date;
        if (to < from)
        {
            (from, to) = (to, from);
        }

        return (from, to);
    }

    private (int Year, int Month, DateTime Start, DateTime End) ResolveYearMonth(HrmAnalyticsReportFilterInput filter)
    {
        var year = filter.Year is >= 1900 and <= 2999 ? filter.Year!.Value : CurrentYear;
        var month = filter.Month is >= 1 and <= 12 ? filter.Month!.Value : CurrentMonth;
        var start = new DateTime(year, month, 1);
        return (year, month, start, start.AddMonths(1));
    }

    private static string TimeLabel(DateTime? value) =>
        value.HasValue ? value.Value.ToString("HH:mm", CultureInfo.InvariantCulture) : string.Empty;

    private IQueryable<Domain.HRM.Entities.AttendanceRecord> BuildDailyAttendanceQuery(
        HrmAnalyticsReportFilterInput filter,
        DateTime from,
        DateTime to)
    {
        var query = _db.AttendanceRecords.AsNoTracking()
            .Where(x => x.AttendanceDate >= from && x.AttendanceDate < to.AddDays(1));

        var branchIds = CombineIds(filter.BranchId, filter.BranchIds);
        if (branchIds.Length > 0)
        {
            query = query.Where(x =>
                x.Employee != null &&
                x.Employee.BranchId.HasValue &&
                branchIds.Contains(x.Employee.BranchId.Value));
        }

        var departmentIds = CombineIds(filter.DepartmentId, filter.DepartmentIds);
        if (departmentIds.Length > 0)
        {
            query = query.Where(x =>
                x.Employee != null &&
                x.Employee.DepartmentId.HasValue &&
                departmentIds.Contains(x.Employee.DepartmentId.Value));
        }

        var sectionIds = CombineIds(filter.SectionId, filter.SectionIds);
        if (sectionIds.Length > 0)
        {
            query = query.Where(x =>
                x.Employee != null &&
                x.Employee.SectionId.HasValue &&
                sectionIds.Contains(x.Employee.SectionId.Value));
        }

        var employeeIds = CombineIds(filter.EmployeeId, filter.EmployeeIds);
        if (employeeIds.Length > 0)
        {
            query = query.Where(x => employeeIds.Contains(x.EmployeeId));
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            AttendanceStatusValues.TryCanonicalize(filter.Status, out var status))
        {
            query = query.Where(x => x.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(x =>
                (x.Employee != null && (
                    x.Employee.EmployeeNo.Contains(term) ||
                    x.Employee.FirstName.Contains(term) ||
                    (x.Employee.MiddleName != null && x.Employee.MiddleName.Contains(term)) ||
                    x.Employee.LastName.Contains(term))) ||
                (x.Remarks != null && x.Remarks.Contains(term)));
        }

        return query;
    }

    private async Task<HrmReportPageResult> GetDailyAttendancePageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var defaultFrom = new DateTime(Today.Year, Today.Month, 1);
        var (from, to) = ResolveDateRange(filter.FromDate, filter.ToDate, defaultFrom, Today);
        var query = BuildDailyAttendanceQuery(filter, from, to);

        var total = await query.CountAsync(cancellationToken);
        var descending = !string.Equals(filter.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        var sortBy = (filter.SortBy ?? string.Empty).Trim().ToLowerInvariant();
        query = sortBy switch
        {
            "employeeno" => descending
                ? query.OrderByDescending(x => x.Employee!.EmployeeNo).ThenByDescending(x => x.AttendanceDate)
                : query.OrderBy(x => x.Employee!.EmployeeNo).ThenBy(x => x.AttendanceDate),
            "employeename" => descending
                ? query.OrderByDescending(x => x.Employee!.FirstName).ThenByDescending(x => x.Employee!.LastName)
                : query.OrderBy(x => x.Employee!.FirstName).ThenBy(x => x.Employee!.LastName),
            "status" => descending
                ? query.OrderByDescending(x => x.Status).ThenByDescending(x => x.AttendanceDate)
                : query.OrderBy(x => x.Status).ThenBy(x => x.AttendanceDate),
            "workhours" => descending
                ? query.OrderByDescending(x => x.WorkMinutes).ThenByDescending(x => x.AttendanceDate)
                : query.OrderBy(x => x.WorkMinutes).ThenBy(x => x.AttendanceDate),
            _ => descending
                ? query.OrderByDescending(x => x.AttendanceDate).ThenByDescending(x => x.Employee!.EmployeeNo)
                : query.OrderBy(x => x.AttendanceDate).ThenBy(x => x.Employee!.EmployeeNo)
        };

        if (!allRows)
        {
            query = query.Skip(Skip(filter)).Take(PageSize(filter));
        }

        var items = await query
            .Select(x => new
            {
                x.AttendanceDate,
                x.CheckInTime,
                x.CheckOutTime,
                x.Status,
                x.WorkMinutes,
                x.OvertimeMinutes,
                x.IsLate,
                x.IsEarlyOut,
                x.Source,
                EmployeeNo = x.Employee != null ? x.Employee.EmployeeNo : string.Empty,
                FirstName = x.Employee != null ? x.Employee.FirstName : string.Empty,
                MiddleName = x.Employee != null ? x.Employee.MiddleName : null,
                LastName = x.Employee != null ? x.Employee.LastName : string.Empty,
                BranchName = x.Employee != null && x.Employee.Branch != null ? x.Employee.Branch.Name : null,
                DepartmentName = x.Employee != null && x.Employee.Department != null ? x.Employee.Department.Name : null
            })
            .ToListAsync(cancellationToken);

        var rows = items.Select(x => Row(
                ("attendanceDate", x.AttendanceDate),
                ("employeeNo", x.EmployeeNo),
                ("employeeName", EmployeeName(x.FirstName, x.MiddleName, x.LastName)),
                ("branch", x.BranchName ?? string.Empty),
                ("department", x.DepartmentName ?? string.Empty),
                ("status", x.Status),
                ("checkIn", TimeLabel(x.CheckInTime)),
                ("checkOut", TimeLabel(x.CheckOutTime)),
                ("workHours", Math.Round(x.WorkMinutes / 60m, 2)),
                ("overtimeHours", Math.Round(x.OvertimeMinutes / 60m, 2)),
                ("isLate", x.IsLate ? "Yes" : "No"),
                ("isEarlyOut", x.IsEarlyOut ? "Yes" : "No"),
                ("source", x.Source)))
            .ToList();

        return new HrmReportPageResult(rows, total);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetDailyAttendanceSummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var defaultFrom = new DateTime(Today.Year, Today.Month, 1);
        var (from, to) = ResolveDateRange(filter.FromDate, filter.ToDate, defaultFrom, Today);
        var query = BuildDailyAttendanceQuery(filter, from, to);

        var aggregate = await query
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Present = g.Count(x => PresentDayStatuses.Contains(x.Status)),
                Absent = g.Count(x => x.Status == AttendanceStatusValues.Absent),
                Late = g.Count(x => x.IsLate || x.Status == AttendanceStatusValues.Late),
                WorkMinutes = g.Sum(x => (int?)x.WorkMinutes) ?? 0,
                OvertimeMinutes = g.Sum(x => (int?)x.OvertimeMinutes) ?? 0
            })
            .FirstOrDefaultAsync(cancellationToken);

        return Metrics(
            Metric("records", "Attendance records", aggregate?.Total ?? 0, "integer", "Daily attendance rows"),
            Metric("present", "Present", aggregate?.Present ?? 0, "integer", "Present, late or half day"),
            Metric("absent", "Absent", aggregate?.Absent ?? 0, "integer", "Absent records"),
            Metric("late", "Late", aggregate?.Late ?? 0, "integer", "Late arrivals"),
            Metric("workHours", "Work hours", Math.Round((aggregate?.WorkMinutes ?? 0) / 60m, 2), "quantity", "Total worked hours"),
            Metric("overtimeHours", "OT hours", Math.Round((aggregate?.OvertimeMinutes ?? 0) / 60m, 2), "quantity", "Total overtime hours"));
    }

    private sealed class MonthlyAttendanceAggregate
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeNo { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string LastName { get; set; } = string.Empty;
        public Guid? BranchId { get; set; }
        public Guid? DepartmentId { get; set; }
        public int TotalDays { get; set; }
        public int PresentRecords { get; set; }
        public int HalfDayRecords { get; set; }
        public int AbsentRecords { get; set; }
        public int LeaveRecords { get; set; }
        public int LateCount { get; set; }
        public int EarlyOutCount { get; set; }
        public int WorkMinutes { get; set; }
        public int OvertimeMinutes { get; set; }
    }

    private IQueryable<MonthlyAttendanceAggregate> BuildMonthlyAttendanceQuery(
        HrmAnalyticsReportFilterInput filter,
        DateTime start,
        DateTime end)
    {
        var employees = FilterEmployees(_db.Employees.AsNoTracking(), filter, filter.Search)
            .Select(e => new
            {
                e.Id,
                e.EmployeeNo,
                e.FirstName,
                e.MiddleName,
                e.LastName,
                e.BranchId,
                e.DepartmentId
            });

        var records = _db.AttendanceRecords.AsNoTracking()
            .Where(a => a.AttendanceDate >= start && a.AttendanceDate < end);

        var joined = from e in employees
                     join a in records on e.Id equals a.EmployeeId
                     select new { Employee = e, Attendance = a };

        return joined
            .GroupBy(x => new
            {
                x.Employee.Id,
                x.Employee.EmployeeNo,
                x.Employee.FirstName,
                x.Employee.MiddleName,
                x.Employee.LastName,
                x.Employee.BranchId,
                x.Employee.DepartmentId
            })
            .Select(g => new MonthlyAttendanceAggregate
            {
                EmployeeId = g.Key.Id,
                EmployeeNo = g.Key.EmployeeNo,
                FirstName = g.Key.FirstName,
                MiddleName = g.Key.MiddleName,
                LastName = g.Key.LastName,
                BranchId = g.Key.BranchId,
                DepartmentId = g.Key.DepartmentId,
                TotalDays = g.Count(),
                PresentRecords = g.Count(x =>
                    x.Attendance.Status == AttendanceStatusValues.Present ||
                    x.Attendance.Status == AttendanceStatusValues.Late),
                HalfDayRecords = g.Count(x => x.Attendance.Status == AttendanceStatusValues.HalfDay),
                AbsentRecords = g.Count(x => x.Attendance.Status == AttendanceStatusValues.Absent),
                LeaveRecords = g.Count(x => LeaveDayStatuses.Contains(x.Attendance.Status)),
                LateCount = g.Count(x => x.Attendance.IsLate || x.Attendance.Status == AttendanceStatusValues.Late),
                EarlyOutCount = g.Count(x => x.Attendance.IsEarlyOut),
                WorkMinutes = g.Sum(x => (int?)x.Attendance.WorkMinutes) ?? 0,
                OvertimeMinutes = g.Sum(x => (int?)x.Attendance.OvertimeMinutes) ?? 0
            });
    }

    private async Task<HrmReportPageResult> GetMonthlyAttendanceSummaryPageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var (_, _, start, end) = ResolveYearMonth(filter);
        var query = BuildMonthlyAttendanceQuery(filter, start, end);

        var total = await query.CountAsync(cancellationToken);
        var descending = !string.Equals(filter.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        var sortBy = (filter.SortBy ?? string.Empty).Trim().ToLowerInvariant();
        query = sortBy switch
        {
            "employeename" => descending
                ? query.OrderByDescending(x => x.FirstName).ThenByDescending(x => x.LastName)
                : query.OrderBy(x => x.FirstName).ThenBy(x => x.LastName),
            "presentdays" => descending
                ? query.OrderByDescending(x => x.PresentRecords).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.PresentRecords).ThenBy(x => x.EmployeeNo),
            "absentdays" => descending
                ? query.OrderByDescending(x => x.AbsentRecords).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.AbsentRecords).ThenBy(x => x.EmployeeNo),
            "overtimehours" => descending
                ? query.OrderByDescending(x => x.OvertimeMinutes).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.OvertimeMinutes).ThenBy(x => x.EmployeeNo),
            _ => descending
                ? query.OrderByDescending(x => x.EmployeeNo)
                : query.OrderBy(x => x.EmployeeNo)
        };

        if (!allRows)
        {
            query = query.Skip(Skip(filter)).Take(PageSize(filter));
        }

        var items = await query.ToListAsync(cancellationToken);
        var org = await LoadOrgLookupsAsync(cancellationToken);

        var rows = items.Select(x => Row(
                ("employeeNo", x.EmployeeNo),
                ("employeeName", EmployeeName(x.FirstName, x.MiddleName, x.LastName)),
                ("branch", LookupName(org.Branches, x.BranchId)),
                ("department", LookupName(org.Departments, x.DepartmentId)),
                ("totalDays", x.TotalDays),
                ("presentDays", x.PresentRecords + x.HalfDayRecords * 0.5m),
                ("absentDays", x.AbsentRecords),
                ("leaveDays", x.LeaveRecords),
                ("halfDays", x.HalfDayRecords),
                ("lateCount", x.LateCount),
                ("earlyOutCount", x.EarlyOutCount),
                ("workHours", Math.Round(x.WorkMinutes / 60m, 2)),
                ("overtimeHours", Math.Round(x.OvertimeMinutes / 60m, 2))))
            .ToList();

        return new HrmReportPageResult(rows, total);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetMonthlyAttendanceSummaryMetricsAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var (_, _, start, end) = ResolveYearMonth(filter);
        var items = await BuildMonthlyAttendanceQuery(filter, start, end).ToListAsync(cancellationToken);
        var presentDays = items.Sum(x => x.PresentRecords + x.HalfDayRecords * 0.5m);
        var absentDays = items.Sum(x => x.AbsentRecords);

        return Metrics(
            Metric("employees", "Employees", items.Count, "integer", "Employees with attendance records"),
            Metric("presentDays", "Present days", presentDays, "quantity", "Present, late and half days"),
            Metric("absentDays", "Absent days", absentDays, "quantity", "Absent attendance days"),
            Metric("lateCount", "Late arrivals", items.Sum(x => x.LateCount), "integer", "Late attendance records"),
            Metric("workHours", "Work hours", Math.Round(items.Sum(x => x.WorkMinutes) / 60m, 2), "quantity", "Total worked hours"),
            Metric("overtimeHours", "OT hours", Math.Round(items.Sum(x => x.OvertimeMinutes) / 60m, 2), "quantity", "Total overtime hours"));
    }

    private async Task<HrmReportPageResult> GetAbsenteeismPageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var defaultFrom = new DateTime(Today.Year, Today.Month, 1);
        var (from, to) = ResolveDateRange(filter.FromDate, filter.ToDate, defaultFrom, Today);
        var query = BuildMonthlyAttendanceQuery(filter, from, to.AddDays(1));

        var total = await query.CountAsync(cancellationToken);
        var descending = !string.Equals(filter.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        var sortBy = (filter.SortBy ?? string.Empty).Trim().ToLowerInvariant();
        query = sortBy switch
        {
            "employeename" => descending
                ? query.OrderByDescending(x => x.FirstName).ThenByDescending(x => x.LastName)
                : query.OrderBy(x => x.FirstName).ThenBy(x => x.LastName),
            "absentdays" => descending
                ? query.OrderByDescending(x => x.AbsentRecords).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.AbsentRecords).ThenBy(x => x.EmployeeNo),
            "latedays" => descending
                ? query.OrderByDescending(x => x.LateCount).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.LateCount).ThenBy(x => x.EmployeeNo),
            _ => descending
                ? query.OrderByDescending(x => x.AbsentRecords).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.EmployeeNo)
        };

        if (!allRows)
        {
            query = query.Skip(Skip(filter)).Take(PageSize(filter));
        }

        var items = await query.ToListAsync(cancellationToken);
        var org = await LoadOrgLookupsAsync(cancellationToken);

        var rows = items.Select(x =>
        {
            var presentCount = x.PresentRecords + x.HalfDayRecords;
            var rate = x.TotalDays == 0 ? 0m : Math.Round((decimal)presentCount / x.TotalDays * 100m, 1);
            return Row(
                ("employeeNo", x.EmployeeNo),
                ("employeeName", EmployeeName(x.FirstName, x.MiddleName, x.LastName)),
                ("branch", LookupName(org.Branches, x.BranchId)),
                ("department", LookupName(org.Departments, x.DepartmentId)),
                ("totalDays", x.TotalDays),
                ("presentDays", x.PresentRecords + x.HalfDayRecords * 0.5m),
                ("absentDays", x.AbsentRecords),
                ("leaveDays", x.LeaveRecords),
                ("lateCount", x.LateCount),
                ("earlyOutCount", x.EarlyOutCount),
                ("attendanceRate", rate));
        }).ToList();

        return new HrmReportPageResult(rows, total);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetAbsenteeismSummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var defaultFrom = new DateTime(Today.Year, Today.Month, 1);
        var (from, to) = ResolveDateRange(filter.FromDate, filter.ToDate, defaultFrom, Today);
        var items = await BuildMonthlyAttendanceQuery(filter, from, to.AddDays(1)).ToListAsync(cancellationToken);
        var totalDays = items.Sum(x => x.TotalDays);
        var presentRecords = items.Sum(x => x.PresentRecords + x.HalfDayRecords);
        var attendanceRate = totalDays == 0
            ? 0m
            : Math.Round((decimal)presentRecords / totalDays * 100m, 1);

        return Metrics(
            Metric("employees", "Employees", items.Count, "integer", "Employees with attendance records"),
            Metric("totalDays", "Recorded days", totalDays, "integer", "Attendance days in period"),
            Metric("absentDays", "Absent days", items.Sum(x => x.AbsentRecords), "quantity", "Absent attendance days"),
            Metric("lateCount", "Late arrivals", items.Sum(x => x.LateCount), "integer", "Late attendance records"),
            Metric("attendanceRate", "Attendance rate", attendanceRate, "percent", "Present days as % of recorded days"));
    }

    private sealed class OvertimeAggregate
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeNo { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string LastName { get; set; } = string.Empty;
        public Guid? BranchId { get; set; }
        public Guid? DepartmentId { get; set; }
        public int Entries { get; set; }
        public int TotalMinutes { get; set; }
        public int PayableMinutes { get; set; }
        public DateTime? LastOvertimeDate { get; set; }
    }

    private (DateTime From, DateTime To, IQueryable<OvertimeAggregate> Query) BuildOvertimeQuery(
        HrmAnalyticsReportFilterInput filter)
    {
        var defaultFrom = new DateTime(Today.Year, Today.Month, 1);
        var (from, to) = ResolveDateRange(filter.FromDate, filter.ToDate, defaultFrom, Today);
        var toExclusive = to.AddDays(1);

        var employees = FilterEmployees(_db.Employees.AsNoTracking(), filter, filter.Search)
            .Select(e => new
            {
                e.Id,
                e.EmployeeNo,
                e.FirstName,
                e.MiddleName,
                e.LastName,
                e.BranchId,
                e.DepartmentId
            });

        var entries = _db.OvertimeEntries.AsNoTracking()
            .Where(o => o.OvertimeDate >= from && o.OvertimeDate < toExclusive);

        if (!string.IsNullOrWhiteSpace(filter.OvertimeType))
        {
            var type = filter.OvertimeType.Trim();
            entries = entries.Where(o => o.OvertimeType == type);
        }

        var joined = from e in employees
                     join o in entries on e.Id equals o.EmployeeId
                     select new { Employee = e, Entry = o };

        var query = joined
            .GroupBy(x => new
            {
                x.Employee.Id,
                x.Employee.EmployeeNo,
                x.Employee.FirstName,
                x.Employee.MiddleName,
                x.Employee.LastName,
                x.Employee.BranchId,
                x.Employee.DepartmentId
            })
            .Select(g => new OvertimeAggregate
            {
                EmployeeId = g.Key.Id,
                EmployeeNo = g.Key.EmployeeNo,
                FirstName = g.Key.FirstName,
                MiddleName = g.Key.MiddleName,
                LastName = g.Key.LastName,
                BranchId = g.Key.BranchId,
                DepartmentId = g.Key.DepartmentId,
                Entries = g.Count(),
                TotalMinutes = g.Sum(x => (int?)x.Entry.Minutes) ?? 0,
                PayableMinutes = g.Sum(x => x.Entry.IsCalculated ? x.Entry.PayableMinutes : 0),
                LastOvertimeDate = g.Max(x => (DateTime?)x.Entry.OvertimeDate)
            });

        return (from, to, query);
    }

    private async Task<HrmReportPageResult> GetOvertimePageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var (from, to, query) = BuildOvertimeQuery(filter);
        var total = await query.CountAsync(cancellationToken);
        var descending = !string.Equals(filter.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        var sortBy = (filter.SortBy ?? string.Empty).Trim().ToLowerInvariant();
        query = sortBy switch
        {
            "employeename" => descending
                ? query.OrderByDescending(x => x.FirstName).ThenByDescending(x => x.LastName)
                : query.OrderBy(x => x.FirstName).ThenBy(x => x.LastName),
            "payablehours" => descending
                ? query.OrderByDescending(x => x.PayableMinutes).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.PayableMinutes).ThenBy(x => x.EmployeeNo),
            "totalhours" => descending
                ? query.OrderByDescending(x => x.TotalMinutes).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.TotalMinutes).ThenBy(x => x.EmployeeNo),
            "entries" => descending
                ? query.OrderByDescending(x => x.Entries).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.Entries).ThenBy(x => x.EmployeeNo),
            _ => descending
                ? query.OrderByDescending(x => x.EmployeeNo)
                : query.OrderBy(x => x.EmployeeNo)
        };

        if (!allRows)
        {
            query = query.Skip(Skip(filter)).Take(PageSize(filter));
        }

        var items = await query.ToListAsync(cancellationToken);
        var employeeIds = items.Select(x => x.EmployeeId).ToList();
        var adjustments = employeeIds.Count == 0
            ? new Dictionary<Guid, int>()
            : await _db.OvertimeAdjustments.AsNoTracking()
                .Where(x => x.OvertimeDate >= from && x.OvertimeDate < to.AddDays(1) &&
                            employeeIds.Contains(x.EmployeeId))
                .GroupBy(x => x.EmployeeId)
                .Select(g => new { EmployeeId = g.Key, Minutes = g.Sum(x => (int?)x.AdjustmentMinutes) ?? 0 })
                .ToDictionaryAsync(x => x.EmployeeId, x => x.Minutes, cancellationToken);

        var org = await LoadOrgLookupsAsync(cancellationToken);
        var rows = items.Select(x =>
        {
            var adjustmentMinutes = adjustments.TryGetValue(x.EmployeeId, out var adjusted) ? adjusted : 0;
            return Row(
                ("employeeNo", x.EmployeeNo),
                ("employeeName", EmployeeName(x.FirstName, x.MiddleName, x.LastName)),
                ("branch", LookupName(org.Branches, x.BranchId)),
                ("department", LookupName(org.Departments, x.DepartmentId)),
                ("entries", x.Entries),
                ("totalHours", Math.Round(x.TotalMinutes / 60m, 2)),
                ("payableHours", Math.Round(x.PayableMinutes / 60m, 2)),
                ("adjustmentHours", Math.Round(adjustmentMinutes / 60m, 2)),
                ("lastOvertimeDate", x.LastOvertimeDate));
        }).ToList();

        return new HrmReportPageResult(rows, total);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetOvertimeSummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var (fromDate, toDate, query) = BuildOvertimeQuery(filter);
        var items = await query.ToListAsync(cancellationToken);

        var employees = FilterEmployees(_db.Employees.AsNoTracking(), filter, filter.Search)
            .Select(e => e.Id);
        var toExclusive = toDate.AddDays(1);
        var adjustmentMinutes = await (
            from id in employees
            join a in _db.OvertimeAdjustments.AsNoTracking() on id equals a.EmployeeId
            where a.OvertimeDate >= fromDate && a.OvertimeDate < toExclusive
            select a.AdjustmentMinutes
        ).SumAsync(x => (int?)x, cancellationToken) ?? 0;

        return Metrics(
            Metric("employees", "Employees", items.Count, "integer", "Employees with overtime"),
            Metric("entries", "Entries", items.Sum(x => x.Entries), "integer", "Overtime entries"),
            Metric("totalHours", "Total hours", Math.Round(items.Sum(x => x.TotalMinutes) / 60m, 2), "quantity", "Recorded overtime hours"),
            Metric("payableHours", "Payable hours", Math.Round(items.Sum(x => x.PayableMinutes) / 60m, 2), "quantity", "Calculated payable hours"),
            Metric("adjustmentHours", "Adjustment hours", Math.Round(adjustmentMinutes / 60m, 2), "quantity", "Overtime adjustment minutes"));
    }
}
