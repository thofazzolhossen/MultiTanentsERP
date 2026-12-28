using System.Globalization;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Modules;

namespace MultiTERP.Application.Reporting;

/// <summary>
/// Generic export provider for every metadata-driven HRM analytics report.
/// One instance is registered per report key so /Reports/Download can resolve
/// the report by its page key and enforce the page read permission.
/// </summary>
public sealed class HrmAnalyticsReportProvider : IReportProvider
{
    private readonly string _key;
    private readonly IHrmAnalyticsReportService _reports;

    public HrmAnalyticsReportProvider(string key, IHrmAnalyticsReportService reports)
    {
        _key = key;
        _reports = reports;
    }

    public string Key => _key;
    public string PageKey => _key;
    public string ModuleKey => ModuleKeys.Hrm;

    public Task<ReportDocument> BuildAsync(
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default) =>
        _reports.BuildReportAsync(_key, ToFilter(query), context, cancellationToken);

    private static HrmAnalyticsReportFilterInput ToFilter(ReportQuery query) =>
        new()
        {
            BranchId = query.GetGuid("branchId"),
            DepartmentId = query.GetGuid("departmentId"),
            EmployeeId = query.GetGuid("employeeId"),
            SectionId = query.GetGuid("sectionId"),
            BranchIds = query.GetGuids("branchIds"),
            DepartmentIds = query.GetGuids("departmentIds"),
            SectionIds = query.GetGuids("sectionIds"),
            EmployeeIds = query.GetGuids("employeeIds"),
            LeaveTypeId = query.GetGuid("leaveTypeId"),
            FromDate = ParseDate(query.GetString("fromDate")),
            ToDate = ParseDate(query.GetString("toDate")),
            Year = query.GetInt("year"),
            Month = query.GetInt("month"),
            LeaveYear = query.GetInt("leaveYear"),
            Status = query.GetString("status"),
            Search = query.GetString("search"),
            MovementType = query.GetString("movementType"),
            TerminationType = query.GetString("terminationType"),
            EmploymentStatus = query.GetString("employmentStatus"),
            AdjustmentType = query.GetString("adjustmentType"),
            OvertimeType = query.GetString("overtimeType")
        };

    private static DateTime? ParseDate(string? value) =>
        DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed.Date
            : null;
}
