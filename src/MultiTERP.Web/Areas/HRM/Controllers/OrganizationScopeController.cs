using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

/// <summary>
/// Shared branch/department/section lookups used by the HRM organization scope
/// selector rendered in the layout. Every HRM create/update request carries
/// these ids so each inserted row stores its branch, department and section.
/// </summary>
[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class OrganizationScopeController : BaseController
{
    private readonly IBranchService _branches;
    private readonly IDepartmentService _departments;
    private readonly ISectionService _sections;

    public OrganizationScopeController(
        IBranchService branches,
        IDepartmentService departments,
        ISectionService sections)
    {
        _branches = branches;
        _departments = departments;
        _sections = sections;
    }

    [HttpGet]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var branches = await _branches.GetAllAsync(cancellationToken);
        var departments = await _departments.GetAllAsync(cancellationToken);
        var sections = await _sections.GetAllAsync(cancellationToken);

        return Json(new
        {
            branches = branches.Select(x => new { id = x.Id, name = x.Name, code = x.Code }),
            departments = departments.Select(x => new { id = x.Id, name = x.Name, code = x.Code }),
            sections = sections.Select(x => new
            {
                id = x.Id,
                departmentId = x.DepartmentId,
                name = x.Name,
                code = x.Code
            })
        });
    }
}
