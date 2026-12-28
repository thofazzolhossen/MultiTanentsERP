using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.Common;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class OrganizationScopeMappings
{
    /// <summary>
    /// Applies explicit branch/department/section values to an employee record.
    /// </summary>
    public static void ApplyOrganizationScope(
        this Employee employee,
        OrganizationScopedRequest? request)
    {
        if (request is null)
        {
            return;
        }

        if (request.BranchId is Guid branchId && branchId != Guid.Empty)
        {
            employee.BranchId = branchId;
        }

        if (request.DepartmentId is Guid departmentId && departmentId != Guid.Empty)
        {
            employee.DepartmentId = departmentId;
        }

        if (request.SectionId is Guid sectionId && sectionId != Guid.Empty)
        {
            employee.SectionId = sectionId;
        }
    }

    /// <summary>
    /// Copies explicit branch/department/section values from a request onto
    /// the organization-scoped entity. Empty values are ignored so the
    /// DbContext snapshot (employee/parent based) can fill them on save.
    /// </summary>
    public static void ApplyOrganizationScope(
        this IOrganizationScoped entity,
        OrganizationScopedRequest? request)
    {
        if (request is null)
        {
            return;
        }

        if (request.BranchId is Guid branchId && branchId != Guid.Empty)
        {
            entity.BranchId = branchId;
        }

        if (request.DepartmentId is Guid departmentId && departmentId != Guid.Empty)
        {
            entity.DepartmentId = departmentId;
        }

        if (request.SectionId is Guid sectionId && sectionId != Guid.Empty)
        {
            entity.SectionId = sectionId;
        }
    }

    /// <summary>
    /// Copies the organization scope snapshot from an entity to its DTO.
    /// </summary>
    public static T WithOrganizationScope<T>(this T dto, IOrganizationScoped entity)
        where T : OrganizationScopedDto =>
        dto with
        {
            BranchId = entity.BranchId,
            DepartmentId = entity.DepartmentId,
            SectionId = entity.SectionId
        };
}
