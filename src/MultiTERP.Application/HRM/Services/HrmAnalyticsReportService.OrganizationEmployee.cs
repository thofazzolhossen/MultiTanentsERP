using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed partial class HrmAnalyticsReportService
{
    private sealed record OrgLookups(
        Dictionary<Guid, string> Branches,
        Dictionary<Guid, string> BranchCodes,
        Dictionary<Guid, string> Departments,
        Dictionary<Guid, string> DepartmentCodes,
        Dictionary<Guid, string> Sections,
        Dictionary<Guid, string> SectionCodes,
        Dictionary<Guid, string> Designations,
        Dictionary<Guid, string> JobGrades);

    private async Task<OrgLookups> LoadOrgLookupsAsync(CancellationToken cancellationToken)
    {
        var branches = await _db.Branches.AsNoTracking()
            .Select(x => new { x.Id, x.Name, x.Code })
            .ToListAsync(cancellationToken);
        var departments = await _db.Departments.AsNoTracking()
            .Select(x => new { x.Id, x.Name, x.Code })
            .ToListAsync(cancellationToken);
        var sections = await _db.Sections.AsNoTracking()
            .Select(x => new { x.Id, x.Name, x.Code })
            .ToListAsync(cancellationToken);
        var designations = await _db.Designations.AsNoTracking()
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(cancellationToken);
        var jobGrades = await _db.JobGrades.AsNoTracking()
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(cancellationToken);

        return new OrgLookups(
            branches.ToDictionary(x => x.Id, x => x.Name),
            branches.ToDictionary(x => x.Id, x => x.Code),
            departments.ToDictionary(x => x.Id, x => x.Name),
            departments.ToDictionary(x => x.Id, x => x.Code),
            sections.ToDictionary(x => x.Id, x => x.Name),
            sections.ToDictionary(x => x.Id, x => x.Code),
            designations.ToDictionary(x => x.Id, x => x.Name),
            jobGrades.ToDictionary(x => x.Id, x => x.Name));
    }

    private static string LookupName(Dictionary<Guid, string> map, Guid? id) =>
        id.HasValue && map.TryGetValue(id.Value, out var name) ? name : string.Empty;

    private static string LookupCode(Dictionary<Guid, string> map, Guid? id) =>
        id.HasValue && map.TryGetValue(id.Value, out var code) ? code : string.Empty;

    private async Task<IQueryable<Employee>> BuildOrganizationEmployeeQueryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var query = FilterEmployees(_db.Employees.AsNoTracking(), filter, null);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            var branchIds = await _db.Branches.AsNoTracking()
                .Where(x => x.Name.Contains(term) || x.Code.Contains(term))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
            var departmentIds = await _db.Departments.AsNoTracking()
                .Where(x => x.Name.Contains(term) || x.Code.Contains(term))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
            var sectionIds = await _db.Sections.AsNoTracking()
                .Where(x => x.Name.Contains(term) || x.Code.Contains(term))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);

            if (branchIds.Count == 0 && departmentIds.Count == 0 && sectionIds.Count == 0)
            {
                return query.Where(_ => false);
            }

            query = query.Where(x =>
                (x.BranchId.HasValue && branchIds.Contains(x.BranchId.Value)) ||
                (x.DepartmentId.HasValue && departmentIds.Contains(x.DepartmentId.Value)) ||
                (x.SectionId.HasValue && sectionIds.Contains(x.SectionId.Value)));
        }

        return query;
    }

    private async Task<HrmReportPageResult> GetOrganizationStructurePageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var query = await BuildOrganizationEmployeeQueryAsync(filter, cancellationToken);

        var grouped = await query
            .GroupBy(e => new { e.BranchId, e.DepartmentId, e.SectionId })
            .Select(g => new
            {
                g.Key.BranchId,
                g.Key.DepartmentId,
                g.Key.SectionId,
                Employees = g.Count(),
                ActiveEmployees = g.Count(x => x.IsActive),
                InactiveEmployees = g.Count(x => !x.IsActive),
                AverageSalary = g.Average(x => (decimal?)x.MonthlySalary) ?? 0m,
                PayrollCost = g.Sum(x => (decimal?)x.MonthlySalary) ?? 0m
            })
            .ToListAsync(cancellationToken);

        if (grouped.Count == 0)
        {
            return new HrmReportPageResult([], 0);
        }

        var org = await LoadOrgLookupsAsync(cancellationToken);

        var rows = grouped.Select(g => Row(
                ("branch", LookupName(org.Branches, g.BranchId) is { Length: > 0 } branch ? branch : "Unassigned"),
                ("branchCode", LookupCode(org.BranchCodes, g.BranchId)),
                ("department", LookupName(org.Departments, g.DepartmentId) is { Length: > 0 } dept ? dept : "Unassigned"),
                ("departmentCode", LookupCode(org.DepartmentCodes, g.DepartmentId)),
                ("section", LookupName(org.Sections, g.SectionId) is { Length: > 0 } section ? section : "Unassigned"),
                ("sectionCode", LookupCode(org.SectionCodes, g.SectionId)),
                ("employees", g.Employees),
                ("activeEmployees", g.ActiveEmployees),
                ("inactiveEmployees", g.InactiveEmployees),
                ("averageSalary", Math.Round(g.AverageSalary, 2)),
                ("payrollCost", Math.Round(g.PayrollCost, 2))))
            .OrderBy(r => r["branch"]?.ToString())
            .ThenBy(r => r["department"]?.ToString())
            .ThenBy(r => r["section"]?.ToString())
            .ToList();

        return PageInMemory(rows, filter, allRows);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetOrganizationStructureSummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var query = await BuildOrganizationEmployeeQueryAsync(filter, cancellationToken);
        var employees = await query.CountAsync(cancellationToken);
        var active = await query.CountAsync(x => x.IsActive, cancellationToken);
        var payroll = await query.SumAsync(x => (decimal?)x.MonthlySalary, cancellationToken) ?? 0m;
        var branches = await query.Where(x => x.BranchId != null)
            .Select(x => x.BranchId).Distinct().CountAsync(cancellationToken);
        var departments = await query.Where(x => x.DepartmentId != null)
            .Select(x => x.DepartmentId).Distinct().CountAsync(cancellationToken);
        var sections = await query.Where(x => x.SectionId != null)
            .Select(x => x.SectionId).Distinct().CountAsync(cancellationToken);

        return Metrics(
            Metric("employees", "Employees", employees, "integer", "Employees in the selected scope"),
            Metric("activeEmployees", "Active", active, "integer", "Active employees"),
            Metric("branches", "Companies / branches", branches, "integer", "Branches with employees"),
            Metric("departments", "Departments", departments, "integer", "Departments with employees"),
            Metric("sections", "Sections", sections, "integer", "Sections with employees"),
            Metric("payrollCost", "Monthly payroll cost", Math.Round(payroll, 2), "number", "Sum of monthly salaries"));
    }

    private static IQueryable<Employee> SortEmployeeMaster(
        IQueryable<Employee> query,
        string? sortBy,
        string? sortDir)
    {
        var descending = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        return (sortBy ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "employeename" => descending
                ? query.OrderByDescending(x => x.FirstName).ThenByDescending(x => x.LastName)
                : query.OrderBy(x => x.FirstName).ThenBy(x => x.LastName),
            "branch" => descending
                ? query.OrderByDescending(x => x.BranchId).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.BranchId).ThenBy(x => x.EmployeeNo),
            "department" => descending
                ? query.OrderByDescending(x => x.DepartmentId).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.DepartmentId).ThenBy(x => x.EmployeeNo),
            "designation" => descending
                ? query.OrderByDescending(x => x.Designation).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.Designation).ThenBy(x => x.EmployeeNo),
            "joinedon" => descending
                ? query.OrderByDescending(x => x.JoinedOn).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.JoinedOn).ThenBy(x => x.EmployeeNo),
            "employmentstatus" => descending
                ? query.OrderByDescending(x => x.EmploymentStatus).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.EmploymentStatus).ThenBy(x => x.EmployeeNo),
            "monthlysalary" => descending
                ? query.OrderByDescending(x => x.MonthlySalary).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.MonthlySalary).ThenBy(x => x.EmployeeNo),
            _ => descending
                ? query.OrderByDescending(x => x.EmployeeNo)
                : query.OrderBy(x => x.EmployeeNo)
        };
    }

    private async Task<HrmReportPageResult> GetEmployeeMasterPageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var query = FilterEmployees(_db.Employees.AsNoTracking(), filter, filter.Search);
        if (!string.IsNullOrWhiteSpace(filter.EmploymentStatus))
        {
            var status = filter.EmploymentStatus.Trim();
            query = query.Where(x => x.EmploymentStatus == status);
        }

        var total = await query.CountAsync(cancellationToken);
        query = SortEmployeeMaster(query, filter.SortBy, filter.SortDir);
        if (!allRows)
        {
            query = query.Skip(Skip(filter)).Take(PageSize(filter));
        }

        var rows = await query
            .Select(x => new
            {
                x.EmployeeNo,
                x.FirstName,
                x.MiddleName,
                x.LastName,
                x.Email,
                x.PhoneNumber,
                BranchName = x.Branch != null ? x.Branch.Name : null,
                DepartmentName = x.Department != null ? x.Department.Name : null,
                SectionName = x.Section != null ? x.Section.Name : null,
                DesignationName = x.DesignationRecord != null ? x.DesignationRecord.Name : x.Designation,
                JobGradeName = x.JobGradeRecord != null ? x.JobGradeRecord.Name : null,
                EmployeeTypeName = x.EmployeeTypeRecord != null ? x.EmployeeTypeRecord.Name : null,
                x.JoinedOn,
                x.EmploymentStatus,
                x.MonthlySalary
            })
            .ToListAsync(cancellationToken);

        var items = rows.Select(x => Row(
                ("employeeNo", x.EmployeeNo),
                ("employeeName", EmployeeName(x.FirstName, x.MiddleName, x.LastName)),
                ("email", x.Email),
                ("phoneNumber", x.PhoneNumber ?? string.Empty),
                ("branch", x.BranchName ?? string.Empty),
                ("department", x.DepartmentName ?? string.Empty),
                ("section", x.SectionName ?? string.Empty),
                ("designation", x.DesignationName ?? string.Empty),
                ("jobGrade", x.JobGradeName ?? string.Empty),
                ("employeeType", x.EmployeeTypeName ?? string.Empty),
                ("joinedOn", x.JoinedOn),
                ("employmentStatus", x.EmploymentStatus),
                ("monthlySalary", x.MonthlySalary ?? 0m)))
            .ToList();

        return new HrmReportPageResult(items, total);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetEmployeeMasterSummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var query = FilterEmployees(_db.Employees.AsNoTracking(), filter, filter.Search);
        if (!string.IsNullOrWhiteSpace(filter.EmploymentStatus))
        {
            var status = filter.EmploymentStatus.Trim();
            query = query.Where(x => x.EmploymentStatus == status);
        }

        var total = await query.CountAsync(cancellationToken);
        var active = await query.CountAsync(x => x.IsActive, cancellationToken);
        var payroll = await query.SumAsync(x => (decimal?)x.MonthlySalary, cancellationToken) ?? 0m;
        var departments = await query.Where(x => x.DepartmentId != null)
            .Select(x => x.DepartmentId).Distinct().CountAsync(cancellationToken);

        return Metrics(
            Metric("employees", "Employees", total, "integer", "Matching employee records"),
            Metric("activeEmployees", "Active", active, "integer", "Active employees"),
            Metric("departments", "Departments", departments, "integer", "Departments represented"),
            Metric("payrollCost", "Monthly payroll cost", Math.Round(payroll, 2), "number", "Sum of monthly salaries"));
    }

    private async Task<IQueryable<Employee>> BuildHeadcountQueryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var asOf = (filter.ToDate ?? Today).Date;
        var query = _db.Employees.AsNoTracking()
            .Where(x => x.JoinedOn < asOf.AddDays(1) &&
                        (x.TerminationDate == null || x.TerminationDate >= asOf));

        var branchIds = CombineIds(filter.BranchId, filter.BranchIds);
        if (branchIds.Length > 0)
        {
            query = query.Where(x =>
                x.BranchId.HasValue && branchIds.Contains(x.BranchId.Value));
        }

        var departmentIds = CombineIds(filter.DepartmentId, filter.DepartmentIds);
        if (departmentIds.Length > 0)
        {
            query = query.Where(x =>
                x.DepartmentId.HasValue && departmentIds.Contains(x.DepartmentId.Value));
        }

        var sectionIds = CombineIds(filter.SectionId, filter.SectionIds);
        if (sectionIds.Length > 0)
        {
            query = query.Where(x =>
                x.SectionId.HasValue && sectionIds.Contains(x.SectionId.Value));
        }

        var employeeIds = CombineIds(filter.EmployeeId, filter.EmployeeIds);
        if (employeeIds.Length > 0)
        {
            query = query.Where(x => employeeIds.Contains(x.Id));
        }

        if (!string.IsNullOrWhiteSpace(filter.EmploymentStatus))
        {
            var status = filter.EmploymentStatus.Trim();
            query = query.Where(x => x.EmploymentStatus == status);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            var searchBranchIds = await _db.Branches.AsNoTracking()
                .Where(x => x.Name.Contains(term) || x.Code.Contains(term))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
            var searchDepartmentIds = await _db.Departments.AsNoTracking()
                .Where(x => x.Name.Contains(term) || x.Code.Contains(term))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);

            if (searchBranchIds.Count == 0 && searchDepartmentIds.Count == 0)
            {
                return query.Where(_ => false);
            }

            query = query.Where(x =>
                (x.BranchId.HasValue && searchBranchIds.Contains(x.BranchId.Value)) ||
                (x.DepartmentId.HasValue && searchDepartmentIds.Contains(x.DepartmentId.Value)));
        }

        return query;
    }

    private async Task<List<HeadcountAggregate>> GetHeadcountAggregatesAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var query = await BuildHeadcountQueryAsync(filter, cancellationToken);
        return await query
            .GroupBy(e => new { e.BranchId, e.DepartmentId, e.EmploymentStatus })
            .Select(g => new HeadcountAggregate(
                g.Key.BranchId,
                g.Key.DepartmentId,
                g.Key.EmploymentStatus,
                g.Count(),
                g.Average(x => (decimal?)x.MonthlySalary) ?? 0m,
                g.Sum(x => (decimal?)x.MonthlySalary) ?? 0m))
            .ToListAsync(cancellationToken);
    }

    private sealed record HeadcountAggregate(
        Guid? BranchId,
        Guid? DepartmentId,
        string EmploymentStatus,
        int Headcount,
        decimal AverageSalary,
        decimal PayrollCost);

    private async Task<HrmReportPageResult> GetEmployeeHeadcountPageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var aggregates = await GetHeadcountAggregatesAsync(filter, cancellationToken);
        if (aggregates.Count == 0)
        {
            return new HrmReportPageResult([], 0);
        }

        var org = await LoadOrgLookupsAsync(cancellationToken);
        var rows = aggregates.Select(a => Row(
                ("branch", LookupName(org.Branches, a.BranchId) is { Length: > 0 } branch ? branch : "Unassigned"),
                ("department", LookupName(org.Departments, a.DepartmentId) is { Length: > 0 } dept ? dept : "Unassigned"),
                ("employmentStatus", a.EmploymentStatus),
                ("headcount", a.Headcount),
                ("averageSalary", Math.Round(a.AverageSalary, 2)),
                ("payrollCost", Math.Round(a.PayrollCost, 2))))
            .OrderBy(r => r["branch"]?.ToString())
            .ThenBy(r => r["department"]?.ToString())
            .ThenBy(r => r["employmentStatus"]?.ToString())
            .ToList();

        return PageInMemory(rows, filter, allRows);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetEmployeeHeadcountSummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var aggregates = await GetHeadcountAggregatesAsync(filter, cancellationToken);
        var total = aggregates.Sum(x => x.Headcount);
        var active = aggregates.Where(x => string.Equals(x.EmploymentStatus, "Active", StringComparison.OrdinalIgnoreCase))
            .Sum(x => x.Headcount);
        var branches = aggregates.Where(x => x.BranchId.HasValue)
            .Select(x => x.BranchId).Distinct().Count();
        var payroll = aggregates.Sum(x => x.PayrollCost);

        return Metrics(
            Metric("headcount", "Headcount", total, "integer", "Employees active on the selected date"),
            Metric("activeStatus", "Active status", active, "integer", "Employees with Active employment status"),
            Metric("branches", "Companies / branches", branches, "integer", "Branches with headcount"),
            Metric("payrollCost", "Monthly payroll cost", Math.Round(payroll, 2), "number", "Sum of monthly salaries"));
    }

    private sealed class MovementProjection
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeNo { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string LastName { get; set; } = string.Empty;
        public Guid? EmployeeBranchId { get; set; }
        public Guid? EmployeeDepartmentId { get; set; }
        public DateTime Date { get; set; }
        public string Type { get; set; } = string.Empty;
        public Guid? FromBranchId { get; set; }
        public Guid? ToBranchId { get; set; }
        public Guid? FromDepartmentId { get; set; }
        public Guid? ToDepartmentId { get; set; }
        public Guid? FromSectionId { get; set; }
        public Guid? ToSectionId { get; set; }
        public Guid? FromDesignationId { get; set; }
        public Guid? ToDesignationId { get; set; }
        public Guid? FromJobGradeId { get; set; }
        public Guid? ToJobGradeId { get; set; }
        public decimal? PreviousSalary { get; set; }
        public decimal? NewSalary { get; set; }
        public string? Reason { get; set; }
    }

    private (IQueryable<MovementProjection> Transfers, IQueryable<MovementProjection> Promotions) BuildMovementQueries(
        HrmAnalyticsReportFilterInput filter)
    {
        var fromDate = filter.FromDate?.Date;
        var toDate = filter.ToDate?.Date;
        var term = filter.Search?.Trim();

        var transfers = from t in _db.EmployeeTransfers.AsNoTracking()
                        join e in _db.Employees.AsNoTracking() on t.EmployeeId equals e.Id
                        select new { t, e };

        var branchIds = CombineIds(filter.BranchId, filter.BranchIds);
        if (branchIds.Length > 0)
        {
            transfers = transfers.Where(x =>
                x.e.BranchId.HasValue && branchIds.Contains(x.e.BranchId.Value));
        }

        var departmentIds = CombineIds(filter.DepartmentId, filter.DepartmentIds);
        if (departmentIds.Length > 0)
        {
            transfers = transfers.Where(x =>
                x.e.DepartmentId.HasValue && departmentIds.Contains(x.e.DepartmentId.Value));
        }

        var sectionIds = CombineIds(filter.SectionId, filter.SectionIds);
        if (sectionIds.Length > 0)
        {
            transfers = transfers.Where(x =>
                x.e.SectionId.HasValue && sectionIds.Contains(x.e.SectionId.Value));
        }

        var employeeIds = CombineIds(filter.EmployeeId, filter.EmployeeIds);
        if (employeeIds.Length > 0)
        {
            transfers = transfers.Where(x => employeeIds.Contains(x.e.Id));
        }

        if (fromDate.HasValue)
        {
            transfers = transfers.Where(x => x.t.TransferDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            transfers = transfers.Where(x => x.t.TransferDate < toDate.Value.AddDays(1));
        }

        if (!string.IsNullOrWhiteSpace(term))
        {
            transfers = transfers.Where(x =>
                x.e.EmployeeNo.Contains(term) ||
                x.e.FirstName.Contains(term) ||
                (x.e.MiddleName != null && x.e.MiddleName.Contains(term)) ||
                x.e.LastName.Contains(term) ||
                (x.e.Designation != null && x.e.Designation.Contains(term)) ||
                (x.t.Reason != null && x.t.Reason.Contains(term)) ||
                (x.t.Remarks != null && x.t.Remarks.Contains(term)));
        }

        var transferProjection = transfers.Select(x => new MovementProjection
        {
            EmployeeId = x.e.Id,
            EmployeeNo = x.e.EmployeeNo,
            FirstName = x.e.FirstName,
            MiddleName = x.e.MiddleName,
            LastName = x.e.LastName,
            EmployeeBranchId = x.e.BranchId,
            EmployeeDepartmentId = x.e.DepartmentId,
            Date = x.t.TransferDate,
            Type = "Transfer",
            FromBranchId = x.t.FromBranchId,
            ToBranchId = x.t.ToBranchId,
            FromDepartmentId = x.t.FromDepartmentId,
            ToDepartmentId = x.t.ToDepartmentId,
            FromSectionId = x.t.FromSectionId,
            ToSectionId = x.t.ToSectionId,
            FromDesignationId = x.t.FromDesignationId,
            ToDesignationId = x.t.ToDesignationId,
            FromJobGradeId = null,
            ToJobGradeId = null,
            PreviousSalary = null,
            NewSalary = null,
            Reason = x.t.Reason
        });

        var promotions = from p in _db.EmployeePromotions.AsNoTracking()
                         join e in _db.Employees.AsNoTracking() on p.EmployeeId equals e.Id
                         select new { p, e };

        if (branchIds.Length > 0)
        {
            promotions = promotions.Where(x =>
                x.e.BranchId.HasValue && branchIds.Contains(x.e.BranchId.Value));
        }

        if (departmentIds.Length > 0)
        {
            promotions = promotions.Where(x =>
                x.e.DepartmentId.HasValue && departmentIds.Contains(x.e.DepartmentId.Value));
        }

        if (sectionIds.Length > 0)
        {
            promotions = promotions.Where(x =>
                x.e.SectionId.HasValue && sectionIds.Contains(x.e.SectionId.Value));
        }

        if (employeeIds.Length > 0)
        {
            promotions = promotions.Where(x => employeeIds.Contains(x.e.Id));
        }

        if (fromDate.HasValue)
        {
            promotions = promotions.Where(x => x.p.EffectiveDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            promotions = promotions.Where(x => x.p.EffectiveDate < toDate.Value.AddDays(1));
        }

        if (!string.IsNullOrWhiteSpace(term))
        {
            promotions = promotions.Where(x =>
                x.e.EmployeeNo.Contains(term) ||
                x.e.FirstName.Contains(term) ||
                (x.e.MiddleName != null && x.e.MiddleName.Contains(term)) ||
                x.e.LastName.Contains(term) ||
                (x.e.Designation != null && x.e.Designation.Contains(term)) ||
                (x.p.Reason != null && x.p.Reason.Contains(term)) ||
                (x.p.Remarks != null && x.p.Remarks.Contains(term)));
        }

        var promotionProjection = promotions.Select(x => new MovementProjection
        {
            EmployeeId = x.e.Id,
            EmployeeNo = x.e.EmployeeNo,
            FirstName = x.e.FirstName,
            MiddleName = x.e.MiddleName,
            LastName = x.e.LastName,
            EmployeeBranchId = x.e.BranchId,
            EmployeeDepartmentId = x.e.DepartmentId,
            Date = x.p.EffectiveDate,
            Type = "Promotion",
            FromBranchId = null,
            ToBranchId = null,
            FromDepartmentId = null,
            ToDepartmentId = null,
            FromSectionId = null,
            ToSectionId = null,
            FromDesignationId = x.p.FromDesignationId,
            ToDesignationId = x.p.ToDesignationId,
            FromJobGradeId = x.p.FromJobGradeId,
            ToJobGradeId = x.p.ToJobGradeId,
            PreviousSalary = x.p.PreviousSalary,
            NewSalary = x.p.NewSalary,
            Reason = x.p.Reason
        });

        var movementType = filter.MovementType?.Trim();
        if (string.Equals(movementType, "Transfer", StringComparison.OrdinalIgnoreCase))
        {
            promotions = promotions.Where(_ => false);
            promotionProjection = promotionProjection.Where(_ => false);
        }
        else if (string.Equals(movementType, "Promotion", StringComparison.OrdinalIgnoreCase))
        {
            transferProjection = transferProjection.Where(_ => false);
        }

        return (transferProjection, promotionProjection);
    }

    private static string JoinValues(params string?[] values) =>
        string.Join(" / ", values.Where(v => !string.IsNullOrWhiteSpace(v)));

    private async Task<HrmReportPageResult> GetEmployeeMovementPageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var (transfers, promotions) = BuildMovementQueries(filter);
        var combined = transfers.Concat(promotions);

        var descending = !string.Equals(filter.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        var sortBy = (filter.SortBy ?? string.Empty).Trim().ToLowerInvariant();
        combined = sortBy switch
        {
            "employeeno" => descending
                ? combined.OrderByDescending(x => x.EmployeeNo).ThenByDescending(x => x.Date)
                : combined.OrderBy(x => x.EmployeeNo).ThenBy(x => x.Date),
            "employeename" => descending
                ? combined.OrderByDescending(x => x.FirstName).ThenByDescending(x => x.LastName)
                : combined.OrderBy(x => x.FirstName).ThenBy(x => x.LastName),
            "movementtype" => descending
                ? combined.OrderByDescending(x => x.Type).ThenByDescending(x => x.Date)
                : combined.OrderBy(x => x.Type).ThenBy(x => x.Date),
            _ => descending
                ? combined.OrderByDescending(x => x.Date).ThenByDescending(x => x.EmployeeNo)
                : combined.OrderBy(x => x.Date).ThenBy(x => x.EmployeeNo)
        };

        var total = await combined.CountAsync(cancellationToken);
        if (!allRows)
        {
            combined = combined.Skip(Skip(filter)).Take(PageSize(filter));
        }

        var items = await combined.ToListAsync(cancellationToken);
        if (items.Count == 0)
        {
            return new HrmReportPageResult([], total);
        }

        var org = await LoadOrgLookupsAsync(cancellationToken);
        var rows = items.Select(x =>
        {
            string fromValue;
            string toValue;
            if (x.Type == "Promotion")
            {
                fromValue = JoinValues(LookupName(org.Designations, x.FromDesignationId), LookupName(org.JobGrades, x.FromJobGradeId));
                toValue = JoinValues(LookupName(org.Designations, x.ToDesignationId), LookupName(org.JobGrades, x.ToJobGradeId));
            }
            else
            {
                fromValue = JoinValues(
                    LookupName(org.Branches, x.FromBranchId),
                    LookupName(org.Departments, x.FromDepartmentId),
                    LookupName(org.Sections, x.FromSectionId),
                    LookupName(org.Designations, x.FromDesignationId));
                toValue = JoinValues(
                    LookupName(org.Branches, x.ToBranchId),
                    LookupName(org.Departments, x.ToDepartmentId),
                    LookupName(org.Sections, x.ToSectionId),
                    LookupName(org.Designations, x.ToDesignationId));
            }

            var previousSalary = x.PreviousSalary ?? 0m;
            var newSalary = x.NewSalary ?? 0m;
            var salaryChange = x.Type == "Promotion" &&
                               (x.PreviousSalary.HasValue || x.NewSalary.HasValue)
                ? newSalary - previousSalary
                : 0m;

            return Row(
                ("movementDate", x.Date),
                ("movementType", x.Type),
                ("employeeNo", x.EmployeeNo),
                ("employeeName", EmployeeName(x.FirstName, x.MiddleName, x.LastName)),
                ("branch", LookupName(org.Branches, x.EmployeeBranchId)),
                ("department", LookupName(org.Departments, x.EmployeeDepartmentId)),
                ("fromValue", fromValue),
                ("toValue", toValue),
                ("previousSalary", previousSalary),
                ("newSalary", newSalary),
                ("salaryChange", salaryChange),
                ("reason", x.Reason ?? string.Empty));
        }).ToList();

        return new HrmReportPageResult(rows, total);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetEmployeeMovementSummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var (transfers, promotions) = BuildMovementQueries(filter);
        var transferCount = await transfers.CountAsync(cancellationToken);
        var promotionCount = await promotions.CountAsync(cancellationToken);
        var salaryIncrease = await promotions
            .SumAsync(x => (x.NewSalary ?? 0m) - (x.PreviousSalary ?? 0m), cancellationToken);

        return Metrics(
            Metric("movements", "Movements", transferCount + promotionCount, "integer", "Transfers and promotions"),
            Metric("transfers", "Transfers", transferCount, "integer", "Employee transfers"),
            Metric("promotions", "Promotions", promotionCount, "integer", "Employee promotions"),
            Metric("salaryIncrease", "Salary increase", Math.Round(salaryIncrease, 2), "number", "Promotion salary impact"));
    }

    private async Task<HrmReportPageResult> GetEmployeeAttritionPageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var query = BuildAttritionQuery(filter);
        var total = await query.CountAsync(cancellationToken);

        var descending = !string.Equals(filter.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        var sortBy = (filter.SortBy ?? string.Empty).Trim().ToLowerInvariant();
        query = sortBy switch
        {
            "employeeno" => descending
                ? query.OrderByDescending(x => x.Employee.EmployeeNo)
                : query.OrderBy(x => x.Employee.EmployeeNo),
            "employeename" => descending
                ? query.OrderByDescending(x => x.Employee.FirstName).ThenByDescending(x => x.Employee.LastName)
                : query.OrderBy(x => x.Employee.FirstName).ThenBy(x => x.Employee.LastName),
            "terminationtype" => descending
                ? query.OrderByDescending(x => x.TerminationType)
                : query.OrderBy(x => x.TerminationType),
            _ => descending
                ? query.OrderByDescending(x => x.TerminationDate).ThenByDescending(x => x.Employee.EmployeeNo)
                : query.OrderBy(x => x.TerminationDate).ThenBy(x => x.Employee.EmployeeNo)
        };

        if (!allRows)
        {
            query = query.Skip(Skip(filter)).Take(PageSize(filter));
        }

        var items = await query
            .Select(x => new
            {
                x.TerminationDate,
                x.TerminationType,
                x.Reason,
                x.Remarks,
                x.IsEligibleForRehire,
                EmployeeNo = x.Employee.EmployeeNo,
                x.Employee.FirstName,
                x.Employee.MiddleName,
                x.Employee.LastName,
                x.Employee.JoinedOn,
                BranchName = x.Employee.Branch != null ? x.Employee.Branch.Name : null,
                DepartmentName = x.Employee.Department != null ? x.Employee.Department.Name : null,
                DesignationName = x.Employee.DesignationRecord != null
                    ? x.Employee.DesignationRecord.Name
                    : x.Employee.Designation
            })
            .ToListAsync(cancellationToken);

        var rows = items.Select(x =>
        {
            var tenure = Math.Max(0, (x.TerminationDate.Date - x.JoinedOn.Date).Days);
            return Row(
                ("terminationDate", x.TerminationDate),
                ("employeeNo", x.EmployeeNo),
                ("employeeName", EmployeeName(x.FirstName, x.MiddleName, x.LastName)),
                ("branch", x.BranchName ?? string.Empty),
                ("department", x.DepartmentName ?? string.Empty),
                ("designation", x.DesignationName ?? string.Empty),
                ("terminationType", x.TerminationType),
                ("tenureDays", tenure),
                ("rehireEligible", x.IsEligibleForRehire ? "Yes" : "No"),
                ("reason", x.Reason ?? string.Empty),
                ("remarks", x.Remarks ?? string.Empty));
        }).ToList();

        return new HrmReportPageResult(rows, total);
    }

    private IQueryable<EmployeeTermination> BuildAttritionQuery(HrmAnalyticsReportFilterInput filter)
    {
        var query = _db.EmployeeTerminations.AsNoTracking().AsQueryable();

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

        if (!string.IsNullOrWhiteSpace(filter.TerminationType))
        {
            var type = filter.TerminationType.Trim();
            query = query.Where(x => x.TerminationType == type);
        }

        if (filter.FromDate.HasValue)
        {
            var from = filter.FromDate.Value.Date;
            query = query.Where(x => x.TerminationDate >= from);
        }

        if (filter.ToDate.HasValue)
        {
            var to = filter.ToDate.Value.Date;
            query = query.Where(x => x.TerminationDate < to.AddDays(1));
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
                (x.Reason != null && x.Reason.Contains(term)) ||
                (x.Remarks != null && x.Remarks.Contains(term)));
        }

        return query;
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetEmployeeAttritionSummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var query = BuildAttritionQuery(filter);
        var rows = await query
            .Select(x => new
            {
                x.TerminationType,
                x.IsEligibleForRehire,
                x.TerminationDate,
                JoinedOn = x.Employee != null ? x.Employee.JoinedOn : x.TerminationDate
            })
            .ToListAsync(cancellationToken);

        var resignations = rows.Count(x => string.Equals(x.TerminationType, "Resignation", StringComparison.OrdinalIgnoreCase));
        var eligible = rows.Count(x => x.IsEligibleForRehire);
        var averageTenure = rows.Count == 0
            ? 0m
            : Math.Round((decimal)rows.Average(x => Math.Max(0, (x.TerminationDate.Date - x.JoinedOn.Date).Days)), 1);

        return Metrics(
            Metric("terminations", "Terminations", rows.Count, "integer", "Matching termination records"),
            Metric("resignations", "Resignations", resignations, "integer", "Resignation type records"),
            Metric("rehireEligible", "Rehire eligible", eligible, "integer", "Employees eligible for rehire"),
            Metric("averageTenure", "Avg tenure (days)", averageTenure, "quantity", "Average service tenure"));
    }
}
