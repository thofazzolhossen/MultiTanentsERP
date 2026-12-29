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
    /// When <paramref name="allowAll"/> is true, an explicit All flag clears
    /// the corresponding stored value to null (global scope).
    /// </summary>
    public static void ApplyOrganizationScope(
        this IOrganizationScoped entity,
        OrganizationScopedRequest? request,
        bool allowAll = false)
    {
        if (request is null)
        {
            return;
        }

        if (entity is IAllowGlobalOrganizationScope existingGlobalScope)
        {
            existingGlobalScope.PreserveEmptyOrganizationScope = false;
        }

        var preserveEmpty = false;

        if (allowAll && request.AllBranches)
        {
            entity.BranchId = null;
            preserveEmpty = true;
        }
        else if (request.BranchId is Guid branchId && branchId != Guid.Empty)
        {
            entity.BranchId = branchId;
        }

        if (allowAll && request.AllDepartments)
        {
            entity.DepartmentId = null;
            preserveEmpty = true;
        }
        else if (request.DepartmentId is Guid departmentId && departmentId != Guid.Empty)
        {
            entity.DepartmentId = departmentId;
        }

        if (allowAll && request.AllSections)
        {
            entity.SectionId = null;
            preserveEmpty = true;
        }
        else if (request.SectionId is Guid sectionId && sectionId != Guid.Empty)
        {
            entity.SectionId = sectionId;
        }

        if (allowAll && preserveEmpty && entity is IAllowGlobalOrganizationScope globalScope)
        {
            globalScope.PreserveEmptyOrganizationScope = true;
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
