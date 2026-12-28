using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.Reporting;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

/// <summary>
/// Metadata-driven HRM analytics reports. All filters and aggregations are
/// executed on the database, and list pages request one server-side page at a
/// time so 10+ companies and 10k+ employees remain responsive.
/// </summary>
public sealed partial class HrmAnalyticsReportService : IHrmAnalyticsReportService
{
    private const int MaxPageSize = 500;
    private const int DefaultPageSize = 50;

    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public HrmAnalyticsReportService(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    private DateTime Today => _clock.UtcNow.Date;
    private int CurrentYear => _clock.UtcNow.Year;
    private int CurrentMonth => _clock.UtcNow.Month;

    public HrmAnalyticsReportDefinition GetDefinition(string reportKey) =>
        HrmAnalyticsReportCatalog.Find(reportKey)
        ?? throw new NotFoundException("Report", reportKey);

    public Task<HrmReportPageResult> GetPageAsync(
        string reportKey,
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken = default) =>
        ExecutePageAsync(GetDefinition(reportKey).Key, filter, allRows: false, cancellationToken);

    public Task<IReadOnlyList<HrmReportSummaryMetric>> GetSummaryAsync(
        string reportKey,
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken = default)
    {
        var key = GetDefinition(reportKey).Key;
        return key switch
        {
            var k when k == Shared.Modules.PageKeys.HrmOrganizationStructureReport =>
                GetOrganizationStructureSummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmEmployeeMasterReport =>
                GetEmployeeMasterSummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmEmployeeHeadcountReport =>
                GetEmployeeHeadcountSummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmEmployeeMovementReport =>
                GetEmployeeMovementSummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmEmployeeAttritionReport =>
                GetEmployeeAttritionSummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmDailyAttendanceRegisterReport =>
                GetDailyAttendanceSummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmMonthlyAttendanceSummaryReport =>
                GetMonthlyAttendanceSummaryMetricsAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmAbsenteeismReport =>
                GetAbsenteeismSummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmOvertimeReport =>
                GetOvertimeSummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmLeaveUtilizationReport =>
                GetLeaveUtilizationSummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmLeaveLiabilityReport =>
                GetLeaveLiabilitySummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmMonthlyLeaveReport =>
                GetMonthlyLeaveSummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmLeaveAdjustmentReport =>
                GetLeaveAdjustmentSummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmBankTransferReport =>
                GetBankTransferSummaryAsync(filter, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmPayrollCostSummaryReport =>
                GetPayrollCostSummaryMetricsAsync(filter, cancellationToken),
            _ => throw new NotFoundException("Report", reportKey)
        };
    }

    public async Task<HrmReportLookupsDto> GetLookupsAsync(
        string reportKey,
        string? employeeSearch,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        CancellationToken cancellationToken = default)
    {
        GetDefinition(reportKey);

        var branches = await _db.Branches
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var departments = await _db.Departments
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var sections = await _db.Sections
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var leaveTypes = await _db.LeaveTypes
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var employeeQuery = _db.Employees.AsNoTracking().AsQueryable();
        var scopeBranchIds = CombineIds(null, branchIds);
        if (scopeBranchIds.Length > 0)
        {
            employeeQuery = employeeQuery.Where(x =>
                x.BranchId.HasValue && scopeBranchIds.Contains(x.BranchId.Value));
        }

        var scopeDepartmentIds = CombineIds(null, departmentIds);
        if (scopeDepartmentIds.Length > 0)
        {
            employeeQuery = employeeQuery.Where(x =>
                x.DepartmentId.HasValue && scopeDepartmentIds.Contains(x.DepartmentId.Value));
        }

        var scopeSectionIds = CombineIds(null, sectionIds);
        if (scopeSectionIds.Length > 0)
        {
            employeeQuery = employeeQuery.Where(x =>
                x.SectionId.HasValue && scopeSectionIds.Contains(x.SectionId.Value));
        }

        if (!string.IsNullOrWhiteSpace(employeeSearch))
        {
            var term = employeeSearch.Trim();
            employeeQuery = employeeQuery.Where(x =>
                x.EmployeeNo.Contains(term) ||
                x.FirstName.Contains(term) ||
                (x.MiddleName != null && x.MiddleName.Contains(term)) ||
                x.LastName.Contains(term));
        }

        var employeeRows = await employeeQuery
            .OrderBy(x => x.EmployeeNo)
            .Take(50)
            .Select(x => new { x.Id, x.EmployeeNo, x.FirstName, x.MiddleName, x.LastName })
            .ToListAsync(cancellationToken);

        var employees = employeeRows
            .Select(x => new HrmReportEmployeeOptionDto(
                x.Id,
                x.EmployeeNo,
                EmployeeName(x.FirstName, x.MiddleName, x.LastName)))
            .ToList();

        var years = Enumerable.Range(CurrentYear - 2, 5)
            .Reverse()
            .ToList();

        return new HrmReportLookupsDto(branches, departments, sections, leaveTypes, employees, years);
    }

    public async Task<ReportDocument> BuildReportAsync(
        string reportKey,
        HrmAnalyticsReportFilterInput filter,
        ReportBuildContext context,
        CancellationToken cancellationToken = default)
    {
        var definition = GetDefinition(reportKey);
        var result = await ExecutePageAsync(definition.Key, filter, allRows: true, cancellationToken);

        var columns = definition.Columns
            .Select(column => new ReportColumn(
                column.Key,
                column.Header,
                MapColumnType(column.Type),
                column.Weight))
            .ToList();

        var rows = result.Items
            .Select(row => (IReadOnlyList<ReportCell>)definition.Columns
                .Select(column => BuildCell(column, GetRowValue(row, column.Key)))
                .ToList())
            .ToList();

        var filters = await BuildExportFiltersAsync(definition, filter, cancellationToken);

        return new ReportDocument
        {
            Key = definition.Key,
            Title = definition.Title,
            Subtitle = definition.Subtitle,
            TenantName = context.TenantName,
            GeneratedBy = context.UserName,
            GeneratedAt = context.GeneratedAtUtc,
            Filters = filters,
            Columns = columns,
            Rows = rows
        };
    }

    private Task<HrmReportPageResult> ExecutePageAsync(
        string reportKey,
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        filter ??= new HrmAnalyticsReportFilterInput();

        return reportKey switch
        {
            var k when k == Shared.Modules.PageKeys.HrmOrganizationStructureReport =>
                GetOrganizationStructurePageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmEmployeeMasterReport =>
                GetEmployeeMasterPageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmEmployeeHeadcountReport =>
                GetEmployeeHeadcountPageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmEmployeeMovementReport =>
                GetEmployeeMovementPageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmEmployeeAttritionReport =>
                GetEmployeeAttritionPageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmDailyAttendanceRegisterReport =>
                GetDailyAttendancePageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmMonthlyAttendanceSummaryReport =>
                GetMonthlyAttendanceSummaryPageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmAbsenteeismReport =>
                GetAbsenteeismPageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmOvertimeReport =>
                GetOvertimePageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmLeaveUtilizationReport =>
                GetLeaveUtilizationPageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmLeaveLiabilityReport =>
                GetLeaveLiabilityPageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmMonthlyLeaveReport =>
                GetMonthlyLeavePageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmLeaveAdjustmentReport =>
                GetLeaveAdjustmentPageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmBankTransferReport =>
                GetBankTransferPageAsync(filter, allRows, cancellationToken),
            var k when k == Shared.Modules.PageKeys.HrmPayrollCostSummaryReport =>
                GetPayrollCostSummaryPageAsync(filter, allRows, cancellationToken),
            _ => throw new NotFoundException("Report", reportKey)
        };
    }

    private async Task<IReadOnlyList<ReportFilter>> BuildExportFiltersAsync(
        HrmAnalyticsReportDefinition definition,
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var filters = new List<ReportFilter>();

        foreach (var definitionFilter in definition.Filters)
        {
            var value = definitionFilter.Key switch
            {
                "branchId" => await BranchLabelAsync(filter.BranchId, cancellationToken),
                "branchIds" => await BranchLabelsAsync(CombineIds(filter.BranchId, filter.BranchIds), cancellationToken),
                "departmentId" => await DepartmentLabelAsync(filter.DepartmentId, cancellationToken),
                "departmentIds" => await DepartmentLabelsAsync(CombineIds(filter.DepartmentId, filter.DepartmentIds), cancellationToken),
                "sectionId" => await SectionLabelAsync(filter.SectionId, cancellationToken),
                "sectionIds" => await SectionLabelsAsync(CombineIds(filter.SectionId, filter.SectionIds), cancellationToken),
                "leaveTypeId" => await LeaveTypeLabelAsync(filter.LeaveTypeId, cancellationToken),
                "employeeId" => await EmployeeLabelAsync(filter.EmployeeId, cancellationToken),
                "employeeIds" => await EmployeeLabelsAsync(CombineIds(filter.EmployeeId, filter.EmployeeIds), cancellationToken),
                "fromDate" => filter.FromDate.HasValue
                    ? ReportFormatting.Date(filter.FromDate)
                    : "Default period",
                "toDate" => filter.ToDate.HasValue
                    ? ReportFormatting.Date(filter.ToDate)
                    : "Default period",
                "year" => (filter.Year ?? CurrentYear).ToString(),
                "month" => ReportFormatting.MonthName(filter.Month ?? CurrentMonth),
                "leaveYear" => (filter.LeaveYear ?? CurrentYear).ToString(),
                "status" => string.IsNullOrWhiteSpace(filter.Status) ? "All statuses" : filter.Status!,
                "movementType" => string.IsNullOrWhiteSpace(filter.MovementType) ? "All movements" : filter.MovementType!,
                "terminationType" => string.IsNullOrWhiteSpace(filter.TerminationType) ? "All types" : filter.TerminationType!,
                "employmentStatus" => string.IsNullOrWhiteSpace(filter.EmploymentStatus) ? "All statuses" : filter.EmploymentStatus!,
                "adjustmentType" => string.IsNullOrWhiteSpace(filter.AdjustmentType) ? "All types" : filter.AdjustmentType!,
                "overtimeType" => string.IsNullOrWhiteSpace(filter.OvertimeType) ? "All types" : filter.OvertimeType!,
                "search" => string.IsNullOrWhiteSpace(filter.Search) ? "None" : filter.Search!,
                _ => "-"
            };

            filters.Add(new ReportFilter(definitionFilter.Label, value));
        }

        return filters;
    }

    private async Task<string> BranchLabelAsync(Guid? branchId, CancellationToken cancellationToken)
    {
        if (!IsSet(branchId))
        {
            return "All companies";
        }

        var name = await _db.Branches
            .AsNoTracking()
            .Where(x => x.Id == branchId)
            .Select(x => x.Name)
            .FirstOrDefaultAsync(cancellationToken);
        return string.IsNullOrWhiteSpace(name) ? "Selected company" : name!;
    }

    private async Task<string> DepartmentLabelAsync(Guid? departmentId, CancellationToken cancellationToken)
    {
        if (!IsSet(departmentId))
        {
            return "All departments";
        }

        var name = await _db.Departments
            .AsNoTracking()
            .Where(x => x.Id == departmentId)
            .Select(x => x.Name)
            .FirstOrDefaultAsync(cancellationToken);
        return string.IsNullOrWhiteSpace(name) ? "Selected department" : name!;
    }

    private async Task<string> SectionLabelAsync(Guid? sectionId, CancellationToken cancellationToken)
    {
        if (!IsSet(sectionId))
        {
            return "All sections";
        }

        var name = await _db.Sections
            .AsNoTracking()
            .Where(x => x.Id == sectionId)
            .Select(x => x.Name)
            .FirstOrDefaultAsync(cancellationToken);
        return string.IsNullOrWhiteSpace(name) ? "Selected section" : name!;
    }

    private async Task<string> BranchLabelsAsync(Guid[] ids, CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
        {
            return "All companies";
        }

        var names = await _db.Branches
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .OrderBy(x => x.Name)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);
        return names.Count == 0 ? "Selected companies" : string.Join(", ", names);
    }

    private async Task<string> DepartmentLabelsAsync(Guid[] ids, CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
        {
            return "All departments";
        }

        var names = await _db.Departments
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .OrderBy(x => x.Name)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);
        return names.Count == 0 ? "Selected departments" : string.Join(", ", names);
    }

    private async Task<string> SectionLabelsAsync(Guid[] ids, CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
        {
            return "All sections";
        }

        var names = await _db.Sections
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .OrderBy(x => x.Name)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);
        return names.Count == 0 ? "Selected sections" : string.Join(", ", names);
    }

    private async Task<string> EmployeeLabelsAsync(Guid[] ids, CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
        {
            return "All employees";
        }

        var rows = await _db.Employees
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .OrderBy(x => x.EmployeeNo)
            .Select(x => new { x.EmployeeNo, x.FirstName, x.MiddleName, x.LastName })
            .ToListAsync(cancellationToken);
        return rows.Count == 0
            ? "Selected employees"
            : string.Join(", ", rows.Select(x =>
                $"{x.EmployeeNo} - {EmployeeName(x.FirstName, x.MiddleName, x.LastName)}"));
    }

    private async Task<string> LeaveTypeLabelAsync(Guid? leaveTypeId, CancellationToken cancellationToken)
    {
        if (!IsSet(leaveTypeId))
        {
            return "All leave types";
        }

        var name = await _db.LeaveTypes
            .AsNoTracking()
            .Where(x => x.Id == leaveTypeId)
            .Select(x => x.Name)
            .FirstOrDefaultAsync(cancellationToken);
        return string.IsNullOrWhiteSpace(name) ? "Selected leave type" : name!;
    }

    private async Task<string> EmployeeLabelAsync(Guid? employeeId, CancellationToken cancellationToken)
    {
        if (!IsSet(employeeId))
        {
            return "All employees";
        }

        var row = await _db.Employees
            .AsNoTracking()
            .Where(x => x.Id == employeeId)
            .Select(x => new { x.EmployeeNo, x.FirstName, x.MiddleName, x.LastName })
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? "Selected employee"
            : $"{row.EmployeeNo} - {EmployeeName(row.FirstName, row.MiddleName, row.LastName)}";
    }

    private static ReportColumnType MapColumnType(string type) => type switch
    {
        "number" => ReportColumnType.Number,
        "quantity" => ReportColumnType.Quantity,
        "integer" => ReportColumnType.Integer,
        _ => ReportColumnType.Text
    };

    private static ReportCell BuildCell(HrmReportColumnDefinition column, object? value)
    {
        if (value is null)
        {
            return ReportFormatting.Text(string.Empty);
        }

        switch (column.Type)
        {
            case "number":
                return value is decimal money
                    ? ReportFormatting.Amount(money)
                    : Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture) is var amount
                        ? ReportFormatting.Amount(amount)
                        : ReportFormatting.Text(value.ToString());
            case "quantity":
                return value is decimal qty
                    ? ReportFormatting.Quantity(qty)
                    : ReportFormatting.Quantity(Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture));
            case "integer":
                return ReportFormatting.Integer(Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture));
            case "percent":
                var percent = value is decimal percentValue
                    ? percentValue
                    : Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture);
                return new ReportCell($"{ReportFormatting.FormatQuantity(percent)}%", percent);
            case "date":
                return value is DateTime date
                    ? ReportFormatting.Text(ReportFormatting.Date(date))
                    : value is DateTimeOffset offset
                        ? ReportFormatting.Text(ReportFormatting.Date(offset.DateTime))
                        : ReportFormatting.Text(value.ToString());
            default:
                return ReportFormatting.Text(value.ToString());
        }
    }

    private static object? GetRowValue(IReadOnlyDictionary<string, object?> row, string key)
    {
        if (row.TryGetValue(key, out var value))
        {
            return value;
        }

        foreach (var pair in row)
        {
            if (string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Value;
            }
        }

        return null;
    }

    private static bool IsSet(Guid? id) => id.HasValue && id.Value != Guid.Empty;

    private static Guid[] CombineIds(Guid? single, Guid[]? many) =>
        OrganizationScopeFilter.Combine(single, many);

    private static int PageSize(HrmAnalyticsReportFilterInput filter) =>
        filter.PageSize <= 0
            ? DefaultPageSize
            : Math.Min(filter.PageSize, MaxPageSize);

    private static int Skip(HrmAnalyticsReportFilterInput filter) =>
        Math.Max(filter.Skip, 0);

    private static string EmployeeName(string? first, string? middle, string? last) =>
        string.Join(
            " ",
            new[] { first, middle, last }.Where(part => !string.IsNullOrWhiteSpace(part)));

    private static Dictionary<string, object?> Row(params (string Key, object? Value)[] pairs)
    {
        var row = new Dictionary<string, object?>(pairs.Length, StringComparer.Ordinal);
        foreach (var (key, value) in pairs)
        {
            row[key] = value;
        }

        return row;
    }

    private IQueryable<Employee> FilterEmployees(
        IQueryable<Employee> query,
        HrmAnalyticsReportFilterInput filter,
        string? search)
    {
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

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                x.EmployeeNo.Contains(term) ||
                x.FirstName.Contains(term) ||
                (x.MiddleName != null && x.MiddleName.Contains(term)) ||
                x.LastName.Contains(term) ||
                x.Email.Contains(term) ||
                (x.Designation != null && x.Designation.Contains(term)));
        }

        return query;
    }

    private static HrmReportPageResult PageInMemory(
        List<Dictionary<string, object?>> rows,
        HrmAnalyticsReportFilterInput filter,
        bool allRows)
    {
        if (!string.IsNullOrWhiteSpace(filter.SortBy))
        {
            var sortKey = filter.SortBy!.Trim();
            var descending = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
            var hasKey = rows.Count == 0 || rows[0].ContainsKey(sortKey);
            if (hasKey)
            {
                IOrderedEnumerable<Dictionary<string, object?>> ordered = descending
                    ? rows.OrderByDescending(row => row.TryGetValue(sortKey, out var value) ? value : null, ValueComparer.Instance)
                    : rows.OrderBy(row => row.TryGetValue(sortKey, out var value) ? value : null, ValueComparer.Instance);
                rows = ordered.ToList();
            }
        }

        var total = rows.Count;
        if (!allRows)
        {
            rows = rows.Skip(Skip(filter)).Take(PageSize(filter)).ToList();
        }

        return new HrmReportPageResult(rows, total);
    }

    private sealed class ValueComparer : IComparer<object?>
    {
        public static readonly ValueComparer Instance = new();

        public int Compare(object? x, object? y)
        {
            if (ReferenceEquals(x, y))
            {
                return 0;
            }

            if (x is null)
            {
                return -1;
            }

            if (y is null)
            {
                return 1;
            }

            if (x is string sx && y is string sy)
            {
                return string.Compare(sx, sy, StringComparison.OrdinalIgnoreCase);
            }

            if (x is IComparable comparable && x.GetType() == y.GetType())
            {
                return comparable.CompareTo(y);
            }

            return string.Compare(x.ToString(), y.ToString(), StringComparison.OrdinalIgnoreCase);
        }
    }

    private static IReadOnlyList<HrmReportSummaryMetric> Metrics(params HrmReportSummaryMetric[] metrics) => metrics;

    private static HrmReportSummaryMetric Metric(
        string key,
        string label,
        decimal value,
        string format = "number",
        string? footnote = null) =>
        new(key, label, value, format, footnote);
}
