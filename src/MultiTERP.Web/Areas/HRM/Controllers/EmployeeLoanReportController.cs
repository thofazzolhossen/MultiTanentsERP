using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class EmployeeLoanReportController : PayrollControllerBase
{
    private readonly IEmployeeLoanApplicationService _loans;

    public EmployeeLoanReportController(IEmployeeLoanApplicationService loans, IPermissionService permissions)
        : base(permissions)
    {
        _loans = loans;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeLoanReport, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeLoanReport, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        Guid? branchId,
        string? loanType,
        CancellationToken cancellationToken) =>
        Json(await _loans.GetAllAsync(status, branchId, loanType, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeLoanReport, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _loans.GetLookupsAsync(cancellationToken));
}
