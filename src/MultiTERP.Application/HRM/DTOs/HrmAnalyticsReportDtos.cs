namespace MultiTERP.Application.HRM.DTOs;

/// <summary>
/// Filter input shared by every metadata-driven HRM analytics report.
/// Property names match the query string keys emitted by the shared report page.
/// </summary>
public sealed class HrmAnalyticsReportFilterInput
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? EmployeeId { get; set; }
    public Guid? SectionId { get; set; }
    public Guid[]? BranchIds { get; set; }
    public Guid[]? DepartmentIds { get; set; }
    public Guid[]? SectionIds { get; set; }
    public Guid[]? EmployeeIds { get; set; }
    public Guid? LeaveTypeId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? Year { get; set; }
    public int? Month { get; set; }
    public int? LeaveYear { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public string? MovementType { get; set; }
    public string? TerminationType { get; set; }
    public string? EmploymentStatus { get; set; }
    public string? AdjustmentType { get; set; }
    public string? OvertimeType { get; set; }
    public int Skip { get; set; }
    public int PageSize { get; set; } = 50;
    public string? SortBy { get; set; }
    public string? SortDir { get; set; }
}

public sealed record HrmReportOption(string Value, string Label);

public sealed record HrmReportFilterDefinition(
    string Key,
    string Label,
    string Kind,
    string? Lookup = null,
    string? Placeholder = null,
    IReadOnlyList<HrmReportOption>? Options = null,
    string? Default = null,
    bool Multiple = false);

public sealed record HrmReportColumnDefinition(
    string Key,
    string Header,
    string Type = "text",
    float Weight = 1f,
    IReadOnlyDictionary<string, string>? Tones = null);

public sealed record HrmAnalyticsReportDefinition(
    string Key,
    string PageKey,
    string Title,
    string Subtitle,
    IReadOnlyList<HrmReportFilterDefinition> Filters,
    IReadOnlyList<HrmReportColumnDefinition> Columns);

public sealed record HrmReportSummaryMetric(
    string Key,
    string Label,
    decimal Value,
    string Format = "number",
    string? Footnote = null);

public sealed record HrmReportPageResult(
    IReadOnlyList<IReadOnlyDictionary<string, object?>> Items,
    int TotalCount);

public sealed record HrmReportEmployeeOptionDto(Guid Id, string EmployeeNo, string Name);

public sealed record HrmReportLookupsDto(
    IReadOnlyList<HrmOptionDto> Branches,
    IReadOnlyList<HrmOptionDto> Departments,
    IReadOnlyList<HrmOptionDto> Sections,
    IReadOnlyList<HrmOptionDto> LeaveTypes,
    IReadOnlyList<HrmReportEmployeeOptionDto> Employees,
    IReadOnlyList<int> Years);
