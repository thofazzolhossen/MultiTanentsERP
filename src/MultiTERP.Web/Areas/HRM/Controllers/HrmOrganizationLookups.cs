using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;

namespace MultiTERP.Web.Areas.HRM.Controllers;

/// <summary>
/// Builds the shared branch/department/section/employee lookup payload consumed
/// by the global HRM filter partial and by entry-page scope selectors.
/// </summary>
internal static class HrmOrganizationLookups
{
    public static async Task<Dictionary<string, object?>> BuildAsync(
        IApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var branches = await db.Branches
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.Name, x.Code })
            .ToListAsync(cancellationToken);

        var departments = await db.Departments
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.Name, x.Code })
            .ToListAsync(cancellationToken);

        var sections = await db.Sections
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.DepartmentId, x.Name, x.Code })
            .ToListAsync(cancellationToken);

        var employees = await db.Employees
            .AsNoTracking()
            .OrderBy(x => x.EmployeeNo)
            .Select(x => new
            {
                x.Id,
                x.EmployeeNo,
                x.FirstName,
                x.MiddleName,
                x.LastName,
                x.BranchId,
                x.DepartmentId,
                x.SectionId
            })
            .ToListAsync(cancellationToken);

        return new Dictionary<string, object?>
        {
            ["branches"] = branches,
            ["departments"] = departments,
            ["sections"] = sections,
            ["employees"] = employees.Select(x => new
            {
                id = x.Id,
                employeeNo = x.EmployeeNo,
                name = string.Join(
                    " ",
                    new[] { x.FirstName, x.MiddleName, x.LastName }
                        .Where(part => !string.IsNullOrWhiteSpace(part))
                        .Select(part => part!.Trim())),
                branchId = x.BranchId,
                departmentId = x.DepartmentId,
                sectionId = x.SectionId
            }).ToList()
        };
    }
}
