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
public sealed class EmployeeBenefitRegisterController : PayrollControllerBase
{
    private readonly IEmployeeBenefitRegisterService _register;

    public EmployeeBenefitRegisterController(
        IEmployeeBenefitRegisterService register,
        IPermissionService permissions)
        : base(permissions)
    {
        _register = register;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeBenefitRegister, CrudAction.Read)]
    public IActionResult Index() => View("Index");

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeBenefitRegister, CrudAction.Read)]
    public async Task<IActionResult> List(
        Guid? branchId,
        string? benefitType,
        string? status,
        string? search,
        CancellationToken cancellationToken) =>
        Json(await _register.GetAllAsync(branchId, benefitType, status, search, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeBenefitRegister, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _register.GetLookupsAsync(cancellationToken));
}
