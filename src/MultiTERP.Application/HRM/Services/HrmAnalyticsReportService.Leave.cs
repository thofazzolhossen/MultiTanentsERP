using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Services;

public sealed partial class HrmAnalyticsReportService
{
    private sealed class LeaveBalanceComputed
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeNo { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string LastName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public decimal? MonthlySalary { get; set; }
        public Guid LeaveTypeId { get; set; }
        public string LeaveTypeName { get; set; } = string.Empty;
        public int LeaveYear { get; set; }
        public decimal Entitlement { get; set; }
        public decimal Opening { get; set; }
        public decimal Availed { get; set; }
        public decimal Adjustment { get; set; }
        public decimal Allocated => Entitlement + Opening;
        public decimal Remaining => Allocated + Adjustment - Availed;
        public string FullName => EmployeeName(FirstName, MiddleName, LastName);
    }

    private sealed class LeaveAggregateValue
    {
        public Guid EmployeeId { get; set; }
        public Guid LeaveTypeId { get; set; }
        public decimal Days { get; set; }
    }

    private async Task<List<LeaveBalanceComputed>> LoadLeaveBalancesAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var year = filter.LeaveYear is >= 1900 and <= 2999 ? filter.LeaveYear!.Value : CurrentYear;

        var employees = await FilterEmployees(_db.Employees.AsNoTracking(), filter, filter.Search)
            .Select(e => new
            {
                e.Id,
                e.EmployeeNo,
                e.FirstName,
                e.MiddleName,
                e.LastName,
                BranchName = e.Branch != null ? e.Branch.Name : null,
                DepartmentName = e.Department != null ? e.Department.Name : null,
                e.MonthlySalary
            })
            .ToListAsync(cancellationToken);

        if (employees.Count == 0)
        {
            return [];
        }

        var leaveTypeQuery = _db.LeaveTypes.AsNoTracking().AsQueryable();
        if (IsSet(filter.LeaveTypeId))
        {
            leaveTypeQuery = leaveTypeQuery.Where(x => x.Id == filter.LeaveTypeId);
        }

        var leaveTypes = await leaveTypeQuery
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(cancellationToken);
        if (leaveTypes.Count == 0)
        {
            return [];
        }

        var employeeQuery = FilterEmployees(_db.Employees.AsNoTracking(), filter, filter.Search)
            .Select(e => new { e.Id });

        var typeFilter = IsSet(filter.LeaveTypeId) ? filter.LeaveTypeId : null;

        var policies = await _db.LeavePolicies.AsNoTracking().ToListAsync(cancellationToken);
        var entitlementByType = leaveTypes.ToDictionary(
            x => x.Id,
            x => LeavePolicyResolver.ResolveAnnualEntitlement(x.Id, year, policies));
        var entitlementRows = new List<LeaveAggregateValue>();
        foreach (var employee in employees)
        {
            foreach (var leaveType in leaveTypes)
            {
                var days = entitlementByType.GetValueOrDefault(leaveType.Id);
                if (days != 0m)
                {
                    entitlementRows.Add(new LeaveAggregateValue
                    {
                        EmployeeId = employee.Id,
                        LeaveTypeId = leaveType.Id,
                        Days = days
                    });
                }
            }
        }

        var openingRows = await (
            from e in employeeQuery
            join x in _db.LeaveOpeningBalances.AsNoTracking() on e.Id equals x.EmployeeId
            where x.LeaveYear == year && (typeFilter == null || x.LeaveTypeId == typeFilter)
            group x by new { x.EmployeeId, x.LeaveTypeId } into g
            select new LeaveAggregateValue
            {
                EmployeeId = g.Key.EmployeeId,
                LeaveTypeId = g.Key.LeaveTypeId,
                Days = g.Sum(v => v.OpeningDays)
            }).ToListAsync(cancellationToken);

        var availedRows = await (
            from e in employeeQuery
            join x in _db.LeaveApplications.AsNoTracking() on e.Id equals x.EmployeeId
            where x.Status == LeaveStatusValues.Approved &&
                  x.FromDate.Year == year &&
                  (typeFilter == null || x.LeaveTypeId == typeFilter)
            group x by new { x.EmployeeId, x.LeaveTypeId } into g
            select new LeaveAggregateValue
            {
                EmployeeId = g.Key.EmployeeId,
                LeaveTypeId = g.Key.LeaveTypeId,
                Days = g.Sum(v => v.TotalDays)
            }).ToListAsync(cancellationToken);

        var adjustmentRows = await (
            from e in employeeQuery
            join x in _db.LeaveAdjustments.AsNoTracking() on e.Id equals x.EmployeeId
            where x.LeaveYear == year && (typeFilter == null || x.LeaveTypeId == typeFilter)
            group x by new { x.EmployeeId, x.LeaveTypeId } into g
            select new LeaveAggregateValue
            {
                EmployeeId = g.Key.EmployeeId,
                LeaveTypeId = g.Key.LeaveTypeId,
                Days = g.Sum(v => v.AdjustmentDays)
            }).ToListAsync(cancellationToken);

        var balanceAdjustmentProjection = await (
            from e in employeeQuery
            join x in _db.LeaveBalanceAdjustments.AsNoTracking() on e.Id equals x.EmployeeId
            where x.LeaveYear == year && (typeFilter == null || x.LeaveTypeId == typeFilter)
            group x by new { x.EmployeeId, x.LeaveTypeId } into g
            select new
            {
                g.Key.EmployeeId,
                g.Key.LeaveTypeId,
                Added = g.Sum(v => v.AdjustmentType == LeaveAdjustmentTypeValues.Deduct ? 0m : v.Days),
                Deducted = g.Sum(v => v.AdjustmentType == LeaveAdjustmentTypeValues.Deduct ? v.Days : 0m)
            }).ToListAsync(cancellationToken);

        var correctionRows = await (
            from e in employeeQuery
            join x in _db.LeaveManualCorrections.AsNoTracking() on e.Id equals x.EmployeeId
            where x.LeaveYear == year && (typeFilter == null || x.LeaveTypeId == typeFilter)
            group x by new { x.EmployeeId, x.LeaveTypeId } into g
            select new LeaveAggregateValue
            {
                EmployeeId = g.Key.EmployeeId,
                LeaveTypeId = g.Key.LeaveTypeId,
                Days = g.Sum(v => v.AdjustmentDays)
            }).ToListAsync(cancellationToken);

        var entitlement = entitlementRows.ToDictionary(x => (x.EmployeeId, x.LeaveTypeId), x => x.Days);
        var opening = openingRows.ToDictionary(x => (x.EmployeeId, x.LeaveTypeId), x => x.Days);
        var availed = availedRows.ToDictionary(x => (x.EmployeeId, x.LeaveTypeId), x => x.Days);
        var adjustment = new Dictionary<(Guid EmployeeId, Guid LeaveTypeId), decimal>();

        foreach (var row in adjustmentRows)
        {
            AddDays(adjustment, (row.EmployeeId, row.LeaveTypeId), row.Days);
        }

        foreach (var row in balanceAdjustmentProjection)
        {
            AddDays(adjustment, (row.EmployeeId, row.LeaveTypeId), row.Added - row.Deducted);
        }

        foreach (var row in correctionRows)
        {
            AddDays(adjustment, (row.EmployeeId, row.LeaveTypeId), row.Days);
        }

        var employeeMap = employees.ToDictionary(x => x.Id);
        var typeMap = leaveTypes.ToDictionary(x => x.Id, x => x.Name);
        var keys = new HashSet<(Guid EmployeeId, Guid LeaveTypeId)>();
        keys.UnionWith(entitlement.Keys);
        keys.UnionWith(opening.Keys);
        keys.UnionWith(availed.Keys);
        keys.UnionWith(adjustment.Keys);

        var rows = new List<LeaveBalanceComputed>(keys.Count);
        foreach (var key in keys)
        {
            if (!employeeMap.TryGetValue(key.EmployeeId, out var employee) ||
                !typeMap.TryGetValue(key.LeaveTypeId, out var leaveTypeName))
            {
                continue;
            }

            var entitlementDays = entitlement.TryGetValue(key, out var e) ? e : 0m;
            var openingDays = opening.TryGetValue(key, out var o) ? o : 0m;
            var availedDays = availed.TryGetValue(key, out var a) ? a : 0m;
            var adjustmentDays = adjustment.TryGetValue(key, out var adj) ? adj : 0m;

            if (entitlementDays == 0m && openingDays == 0m && availedDays == 0m && adjustmentDays == 0m)
            {
                continue;
            }

            rows.Add(new LeaveBalanceComputed
            {
                EmployeeId = employee.Id,
                EmployeeNo = employee.EmployeeNo,
                FirstName = employee.FirstName,
                MiddleName = employee.MiddleName,
                LastName = employee.LastName,
                BranchName = employee.BranchName ?? string.Empty,
                DepartmentName = employee.DepartmentName ?? string.Empty,
                MonthlySalary = employee.MonthlySalary,
                LeaveTypeId = key.LeaveTypeId,
                LeaveTypeName = leaveTypeName,
                LeaveYear = year,
                Entitlement = entitlementDays,
                Opening = openingDays,
                Availed = availedDays,
                Adjustment = adjustmentDays
            });
        }

        return rows
            .OrderBy(x => x.EmployeeNo)
            .ThenBy(x => x.LeaveTypeName)
            .ToList();
    }

    private static void AddDays(
        Dictionary<(Guid EmployeeId, Guid LeaveTypeId), decimal> dictionary,
        (Guid EmployeeId, Guid LeaveTypeId) key,
        decimal delta)
    {
        dictionary[key] = dictionary.TryGetValue(key, out var existing) ? existing + delta : delta;
    }

    private async Task<HrmReportPageResult> GetLeaveUtilizationPageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var balances = await LoadLeaveBalancesAsync(filter, cancellationToken);
        var rows = balances.Select(x =>
        {
            var utilization = x.Allocated > 0m
                ? Math.Round(x.Availed / x.Allocated * 100m, 1)
                : 0m;
            return Row(
                ("employeeNo", x.EmployeeNo),
                ("employeeName", x.FullName),
                ("branch", x.BranchName),
                ("department", x.DepartmentName),
                ("leaveType", x.LeaveTypeName),
                ("leaveYear", x.LeaveYear),
                ("entitlementDays", x.Entitlement),
                ("openingDays", x.Opening),
                ("allocatedDays", x.Allocated),
                ("availedDays", x.Availed),
                ("adjustmentDays", x.Adjustment),
                ("remainingDays", x.Remaining),
                ("utilizationPercent", utilization));
        }).ToList();

        return PageInMemory(rows, filter, allRows);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetLeaveUtilizationSummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var balances = await LoadLeaveBalancesAsync(filter, cancellationToken);
        var allocated = balances.Sum(x => x.Allocated);
        var availed = balances.Sum(x => x.Availed);
        var utilization = allocated > 0m
            ? Math.Round(availed / allocated * 100m, 1)
            : 0m;

        return Metrics(
            Metric("employees", "Employees", balances.Select(x => x.EmployeeId).Distinct().Count(), "integer", "Employees with leave balances"),
            Metric("allocatedDays", "Allocated days", allocated, "quantity", "Entitlement and opening days"),
            Metric("availedDays", "Availed days", availed, "quantity", "Approved leave days"),
            Metric("adjustmentDays", "Adjustments", balances.Sum(x => x.Adjustment), "quantity", "Net adjustment days"),
            Metric("remainingDays", "Remaining days", balances.Sum(x => x.Remaining), "quantity", "Available leave days"),
            Metric("utilizationPercent", "Utilization", utilization, "percent", "Availed as % of allocated"));
    }

    private async Task<HrmReportPageResult> GetLeaveLiabilityPageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var balances = await LoadLeaveBalancesAsync(filter, cancellationToken);
        var rows = balances
            .Where(x => x.Remaining > 0m)
            .Select(x =>
            {
                var salary = x.MonthlySalary ?? 0m;
                var dailyRate = Math.Round(salary / 30m, 2);
                var liability = Math.Round(x.Remaining * salary / 30m, 2);
                return Row(
                    ("employeeNo", x.EmployeeNo),
                    ("employeeName", x.FullName),
                    ("branch", x.BranchName),
                    ("department", x.DepartmentName),
                    ("leaveType", x.LeaveTypeName),
                    ("leaveYear", x.LeaveYear),
                    ("remainingDays", x.Remaining),
                    ("monthlySalary", salary),
                    ("dailyRate", dailyRate),
                    ("liabilityAmount", liability));
            })
            .ToList();

        return PageInMemory(rows, filter, allRows);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetLeaveLiabilitySummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var balances = (await LoadLeaveBalancesAsync(filter, cancellationToken))
            .Where(x => x.Remaining > 0m)
            .ToList();
        var liability = balances.Sum(x => Math.Round(x.Remaining * (x.MonthlySalary ?? 0m) / 30m, 2));

        return Metrics(
            Metric("employees", "Employees", balances.Select(x => x.EmployeeId).Distinct().Count(), "integer", "Employees with leave liability"),
            Metric("remainingDays", "Remaining days", balances.Sum(x => x.Remaining), "quantity", "Outstanding leave days"),
            Metric("liabilityAmount", "Total liability", liability, "number", "Estimated outstanding leave liability"));
    }

    private sealed class MonthlyLeaveAggregate
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeNo { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string LastName { get; set; } = string.Empty;
        public Guid? BranchId { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid LeaveTypeId { get; set; }
        public int Applications { get; set; }
        public decimal TotalDays { get; set; }
        public decimal ApprovedDays { get; set; }
        public decimal PendingDays { get; set; }
        public decimal RejectedDays { get; set; }
        public decimal CancelledDays { get; set; }
    }

    private IQueryable<MonthlyLeaveAggregate> BuildMonthlyLeaveQuery(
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

        var applications = _db.LeaveApplications.AsNoTracking()
            .Where(a => a.FromDate < end && a.ToDate >= start);

        if (IsSet(filter.LeaveTypeId))
        {
            applications = applications.Where(a => a.LeaveTypeId == filter.LeaveTypeId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            !string.Equals(filter.Status.Trim(), "All", StringComparison.OrdinalIgnoreCase) &&
            LeaveStatusValues.TryCanonicalize(filter.Status, out var status))
        {
            applications = applications.Where(a => a.Status == status);
        }

        var joined = from e in employees
                     join a in applications on e.Id equals a.EmployeeId
                     select new { Employee = e, Application = a };

        return joined
            .GroupBy(x => new
            {
                x.Employee.Id,
                x.Employee.EmployeeNo,
                x.Employee.FirstName,
                x.Employee.MiddleName,
                x.Employee.LastName,
                x.Employee.BranchId,
                x.Employee.DepartmentId,
                x.Application.LeaveTypeId
            })
            .Select(g => new MonthlyLeaveAggregate
            {
                EmployeeId = g.Key.Id,
                EmployeeNo = g.Key.EmployeeNo,
                FirstName = g.Key.FirstName,
                MiddleName = g.Key.MiddleName,
                LastName = g.Key.LastName,
                BranchId = g.Key.BranchId,
                DepartmentId = g.Key.DepartmentId,
                LeaveTypeId = g.Key.LeaveTypeId,
                Applications = g.Count(),
                TotalDays = g.Sum(x => x.Application.TotalDays),
                ApprovedDays = g.Sum(x => x.Application.Status == LeaveStatusValues.Approved ? x.Application.TotalDays : 0m),
                PendingDays = g.Sum(x => x.Application.Status == LeaveStatusValues.Pending ? x.Application.TotalDays : 0m),
                RejectedDays = g.Sum(x => x.Application.Status == LeaveStatusValues.Rejected ? x.Application.TotalDays : 0m),
                CancelledDays = g.Sum(x => x.Application.Status == LeaveStatusValues.Cancelled ? x.Application.TotalDays : 0m)
            });
    }

    private async Task<HrmReportPageResult> GetMonthlyLeavePageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var (_, _, start, end) = ResolveYearMonth(filter);
        var query = BuildMonthlyLeaveQuery(filter, start, end);

        var total = await query.CountAsync(cancellationToken);
        var descending = !string.Equals(filter.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        var sortBy = (filter.SortBy ?? string.Empty).Trim().ToLowerInvariant();
        query = sortBy switch
        {
            "employeename" => descending
                ? query.OrderByDescending(x => x.FirstName).ThenByDescending(x => x.LastName)
                : query.OrderBy(x => x.FirstName).ThenBy(x => x.LastName),
            "applications" => descending
                ? query.OrderByDescending(x => x.Applications).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.Applications).ThenBy(x => x.EmployeeNo),
            "totaldays" => descending
                ? query.OrderByDescending(x => x.TotalDays).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.TotalDays).ThenBy(x => x.EmployeeNo),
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
        var leaveTypes = await _db.LeaveTypes.AsNoTracking()
            .Select(x => new { x.Id, x.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var rows = items.Select(x => Row(
                ("employeeNo", x.EmployeeNo),
                ("employeeName", EmployeeName(x.FirstName, x.MiddleName, x.LastName)),
                ("branch", LookupName(org.Branches, x.BranchId)),
                ("department", LookupName(org.Departments, x.DepartmentId)),
                ("leaveType", leaveTypes.TryGetValue(x.LeaveTypeId, out var typeName) ? typeName : string.Empty),
                ("applications", x.Applications),
                ("totalDays", x.TotalDays),
                ("approvedDays", x.ApprovedDays),
                ("pendingDays", x.PendingDays),
                ("rejectedDays", x.RejectedDays),
                ("cancelledDays", x.CancelledDays)))
            .ToList();

        return new HrmReportPageResult(rows, total);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetMonthlyLeaveSummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var (_, _, start, end) = ResolveYearMonth(filter);
        var items = await BuildMonthlyLeaveQuery(filter, start, end).ToListAsync(cancellationToken);

        return Metrics(
            Metric("applications", "Applications", items.Sum(x => x.Applications), "integer", "Leave applications in month"),
            Metric("totalDays", "Total days", items.Sum(x => x.TotalDays), "quantity", "Requested leave days"),
            Metric("approvedDays", "Approved", items.Sum(x => x.ApprovedDays), "quantity", "Approved leave days"),
            Metric("pendingDays", "Pending", items.Sum(x => x.PendingDays), "quantity", "Pending leave days"),
            Metric("rejectedDays", "Rejected", items.Sum(x => x.RejectedDays), "quantity", "Rejected leave days"),
            Metric("employees", "Employees", items.Select(x => x.EmployeeId).Distinct().Count(), "integer", "Employees with leave applications"));
    }

    private sealed class LeaveAdjustmentProjection
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeNo { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string LastName { get; set; } = string.Empty;
        public Guid? BranchId { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid LeaveTypeId { get; set; }
        public int LeaveYear { get; set; }
        public DateTime AdjustmentDate { get; set; }
        public string AdjustmentType { get; set; } = string.Empty;
        public decimal Days { get; set; }
        public decimal PreviousBalance { get; set; }
        public decimal NewBalance { get; set; }
        public string? Reason { get; set; }
    }

    private IQueryable<LeaveAdjustmentProjection> BuildLeaveAdjustmentQuery(HrmAnalyticsReportFilterInput filter)
    {
        var year = filter.LeaveYear is >= 1900 and <= 2999 ? filter.LeaveYear!.Value : CurrentYear;
        var typeFilter = filter.AdjustmentType?.Trim();
        var leaveTypeFilter = IsSet(filter.LeaveTypeId) ? filter.LeaveTypeId : null;
        var from = filter.FromDate?.Date;
        var to = filter.ToDate?.Date;
        if (from.HasValue && to.HasValue && to < from)
        {
            (from, to) = (to, from);
        }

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

        var adjustments = _db.LeaveAdjustments.AsNoTracking()
            .Where(x => x.LeaveYear == year && (leaveTypeFilter == null || x.LeaveTypeId == leaveTypeFilter));
        var balanceAdjustments = _db.LeaveBalanceAdjustments.AsNoTracking()
            .Where(x => x.LeaveYear == year && (leaveTypeFilter == null || x.LeaveTypeId == leaveTypeFilter));
        var corrections = _db.LeaveManualCorrections.AsNoTracking()
            .Where(x => x.LeaveYear == year && (leaveTypeFilter == null || x.LeaveTypeId == leaveTypeFilter));

        if (from.HasValue)
        {
            var fromValue = from.Value;
            adjustments = adjustments.Where(x => x.CreationTime >= fromValue);
            balanceAdjustments = balanceAdjustments.Where(x => x.AdjustmentDate >= fromValue);
            corrections = corrections.Where(x => x.CorrectionDate >= fromValue);
        }

        if (to.HasValue)
        {
            var toExclusive = to.Value.AddDays(1);
            adjustments = adjustments.Where(x => x.CreationTime < toExclusive);
            balanceAdjustments = balanceAdjustments.Where(x => x.AdjustmentDate < toExclusive);
            corrections = corrections.Where(x => x.CorrectionDate < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(typeFilter) &&
            !string.Equals(typeFilter, "All", StringComparison.OrdinalIgnoreCase))
        {
            if (string.Equals(typeFilter, "Correction", StringComparison.OrdinalIgnoreCase))
            {
                adjustments = adjustments.Where(_ => false);
                balanceAdjustments = balanceAdjustments.Where(_ => false);
            }
            else if (string.Equals(typeFilter, "Add", StringComparison.OrdinalIgnoreCase))
            {
                adjustments = adjustments.Where(x => x.AdjustmentDays >= 0m);
                balanceAdjustments = balanceAdjustments.Where(x => x.AdjustmentType == LeaveAdjustmentTypeValues.Add);
                corrections = corrections.Where(_ => false);
            }
            else if (string.Equals(typeFilter, "Deduct", StringComparison.OrdinalIgnoreCase))
            {
                adjustments = adjustments.Where(x => x.AdjustmentDays < 0m);
                balanceAdjustments = balanceAdjustments.Where(x => x.AdjustmentType == LeaveAdjustmentTypeValues.Deduct);
                corrections = corrections.Where(_ => false);
            }
            else
            {
                adjustments = adjustments.Where(_ => false);
                balanceAdjustments = balanceAdjustments.Where(_ => false);
                corrections = corrections.Where(_ => false);
            }
        }

        var adjustmentProjection = from x in adjustments
                                   join e in employees on x.EmployeeId equals e.Id
                                   select new LeaveAdjustmentProjection
                                   {
                                       EmployeeId = e.Id,
                                       EmployeeNo = e.EmployeeNo,
                                       FirstName = e.FirstName,
                                       MiddleName = e.MiddleName,
                                       LastName = e.LastName,
                                       BranchId = e.BranchId,
                                       DepartmentId = e.DepartmentId,
                                       LeaveTypeId = x.LeaveTypeId,
                                       LeaveYear = x.LeaveYear,
                                       AdjustmentDate = x.CreationTime,
                                       AdjustmentType = x.AdjustmentDays >= 0m ? "Add" : "Deduct",
                                       Days = x.AdjustmentDays,
                                       PreviousBalance = x.PreviousBalance,
                                       NewBalance = x.NewBalance,
                                       Reason = x.Reason
                                   };

        var balanceProjection = from x in balanceAdjustments
                                join e in employees on x.EmployeeId equals e.Id
                                select new LeaveAdjustmentProjection
                                {
                                    EmployeeId = e.Id,
                                    EmployeeNo = e.EmployeeNo,
                                    FirstName = e.FirstName,
                                    MiddleName = e.MiddleName,
                                    LastName = e.LastName,
                                    BranchId = e.BranchId,
                                    DepartmentId = e.DepartmentId,
                                    LeaveTypeId = x.LeaveTypeId,
                                    LeaveYear = x.LeaveYear,
                                    AdjustmentDate = x.AdjustmentDate,
                                    AdjustmentType = x.AdjustmentType,
                                    Days = x.AdjustmentType == LeaveAdjustmentTypeValues.Deduct ? -x.Days : x.Days,
                                    PreviousBalance = x.PreviousBalance,
                                    NewBalance = x.NewBalance,
                                    Reason = x.Reason
                                };

        var correctionProjection = from x in corrections
                                   join e in employees on x.EmployeeId equals e.Id
                                   select new LeaveAdjustmentProjection
                                   {
                                       EmployeeId = e.Id,
                                       EmployeeNo = e.EmployeeNo,
                                       FirstName = e.FirstName,
                                       MiddleName = e.MiddleName,
                                       LastName = e.LastName,
                                       BranchId = e.BranchId,
                                       DepartmentId = e.DepartmentId,
                                       LeaveTypeId = x.LeaveTypeId,
                                       LeaveYear = x.LeaveYear,
                                       AdjustmentDate = x.CorrectionDate,
                                       AdjustmentType = "Correction",
                                       Days = x.AdjustmentDays,
                                       PreviousBalance = x.PreviousBalance,
                                       NewBalance = x.CorrectedBalance,
                                       Reason = x.Reason
                                   };

        return adjustmentProjection
            .Concat(balanceProjection)
            .Concat(correctionProjection);
    }

    private async Task<HrmReportPageResult> GetLeaveAdjustmentPageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var query = BuildLeaveAdjustmentQuery(filter);
        var total = await query.CountAsync(cancellationToken);
        var descending = !string.Equals(filter.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        query = descending
            ? query.OrderByDescending(x => x.AdjustmentDate).ThenByDescending(x => x.EmployeeNo)
            : query.OrderBy(x => x.AdjustmentDate).ThenBy(x => x.EmployeeNo);

        if (!allRows)
        {
            query = query.Skip(Skip(filter)).Take(PageSize(filter));
        }

        var items = await query.ToListAsync(cancellationToken);
        var org = await LoadOrgLookupsAsync(cancellationToken);
        var leaveTypes = await _db.LeaveTypes.AsNoTracking()
            .Select(x => new { x.Id, x.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var rows = items.Select(x => Row(
                ("adjustmentDate", x.AdjustmentDate),
                ("adjustmentType", x.AdjustmentType),
                ("employeeNo", x.EmployeeNo),
                ("employeeName", EmployeeName(x.FirstName, x.MiddleName, x.LastName)),
                ("branch", LookupName(org.Branches, x.BranchId)),
                ("department", LookupName(org.Departments, x.DepartmentId)),
                ("leaveType", leaveTypes.TryGetValue(x.LeaveTypeId, out var typeName) ? typeName : string.Empty),
                ("leaveYear", x.LeaveYear),
                ("days", x.Days),
                ("previousBalance", x.PreviousBalance),
                ("newBalance", x.NewBalance),
                ("reason", x.Reason ?? string.Empty)))
            .ToList();

        return new HrmReportPageResult(rows, total);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetLeaveAdjustmentSummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var items = await BuildLeaveAdjustmentQuery(filter)
            .Select(x => new { x.EmployeeId, x.AdjustmentType, x.Days })
            .ToListAsync(cancellationToken);

        return Metrics(
            Metric("adjustments", "Adjustments", items.Count, "integer", "Leave adjustment and correction records"),
            Metric("addedDays", "Added days", items.Where(x => x.Days > 0m).Sum(x => x.Days), "quantity", "Positive adjustment days"),
            Metric("deductedDays", "Deducted days", items.Where(x => x.Days < 0m).Sum(x => -x.Days), "quantity", "Negative adjustment days"),
            Metric("netDays", "Net days", items.Sum(x => x.Days), "quantity", "Net leave balance impact"),
            Metric("corrections", "Corrections", items.Count(x => string.Equals(x.AdjustmentType, "Correction", StringComparison.OrdinalIgnoreCase)), "integer", "Manual balance corrections"),
            Metric("employees", "Employees", items.Select(x => x.EmployeeId).Distinct().Count(), "integer", "Employees with adjustments"));
    }
}
