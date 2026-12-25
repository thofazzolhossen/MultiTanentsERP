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
public sealed class PfStatementController : PayrollControllerBase
{
    private readonly IPfStatementService _statement;

    public PfStatementController(IPfStatementService statement, IPermissionService permissions)
        : base(permissions)
    {
        _statement = statement;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPfStatement, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmPfStatement, CrudAction.Read)]
    public async Task<IActionResult> List(
        int? payYear,
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken) =>
        Json(await _statement.GetAllAsync(payYear, branchId, employeeId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmPfStatement, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _statement.GetLookupsAsync(cancellationToken));
}
