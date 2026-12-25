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
[RequirePermission(PageKeys.HrmLeaveUtilizationReport, CrudAction.Read)]
public sealed class LeaveUtilizationReportController : HrmReportControllerBase
{
    public LeaveUtilizationReportController(IHrmAnalyticsReportService reports)
        : base(reports)
    {
    }

    protected override string ReportKey => PageKeys.HrmLeaveUtilizationReport;
}