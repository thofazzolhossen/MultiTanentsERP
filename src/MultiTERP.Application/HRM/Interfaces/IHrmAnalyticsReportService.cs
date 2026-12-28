using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.Reporting;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IHrmAnalyticsReportService
{
    HrmAnalyticsReportDefinition GetDefinition(string reportKey);

    Task<HrmReportPageResult> GetPageAsync(
        string reportKey,
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HrmReportSummaryMetric>> GetSummaryAsync(
        string reportKey,
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken = default);

    Task<HrmReportLookupsDto> GetLookupsAsync(
        string reportKey,
        string? employeeSearch,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        CancellationToken cancellationToken = default);

    Task<ReportDocument> BuildReportAsync(
        string reportKey,
        HrmAnalyticsReportFilterInput filter,
        ReportBuildContext context,
        CancellationToken cancellationToken = default);
}
