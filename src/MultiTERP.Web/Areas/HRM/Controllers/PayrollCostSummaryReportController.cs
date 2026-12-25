using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
[RequirePermission(PageKeys.HrmPayrollCostSummaryReport, CrudAction.Read)]
public sealed class PayrollCostSummaryReportController : HrmReportControllerBase
{
    public PayrollCostSummaryReportController(IHrmAnalyticsReportService reports)
        : base(reports)
    {
    }

    protected override string ReportKey => PageKeys.HrmPayrollCostSummaryReport;
}