using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

/// <summary>
/// Shared org-unit filters for attendance queries. New rows filter on the
/// branch/department/section snapshot saved with the attendance row; legacy
/// rows without a snapshot fall back to the employee's current assignment.
/// </summary>
internal static class AttendanceOrgFilter
{
    public static Guid[] CleanIds(IEnumerable<Guid>? ids) =>
        (ids ?? [])
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();

    public static IQueryable<AttendanceRecord> Apply(
        IQueryable<AttendanceRecord> query,
        Guid[] employeeIds,
        Guid[] branchIds,
        Guid[] departmentIds,
        Guid[] sectionIds)
    {
        if (employeeIds.Length > 0)
        {
            query = query.Where(x => employeeIds.Contains(x.EmployeeId));
        }

        if (branchIds.Length > 0)
        {
            query = query.Where(x =>
                (x.BranchId.HasValue && branchIds.Contains(x.BranchId.Value)) ||
                (!x.BranchId.HasValue &&
                 x.Employee != null &&
                 x.Employee.BranchId.HasValue &&
                 branchIds.Contains(x.Employee.BranchId.Value)));
        }

        if (departmentIds.Length > 0)
        {
            query = query.Where(x =>
                (x.DepartmentId.HasValue && departmentIds.Contains(x.DepartmentId.Value)) ||
                (!x.DepartmentId.HasValue &&
                 x.Employee != null &&
                 x.Employee.DepartmentId.HasValue &&
                 departmentIds.Contains(x.Employee.DepartmentId.Value)));
        }

        if (sectionIds.Length > 0)
        {
            query = query.Where(x =>
                (x.SectionId.HasValue && sectionIds.Contains(x.SectionId.Value)) ||
                (!x.SectionId.HasValue &&
                 x.Employee != null &&
                 x.Employee.SectionId.HasValue &&
                 sectionIds.Contains(x.Employee.SectionId.Value)));
        }

        return query;
    }

    public static IQueryable<AttendancePunch> Apply(
        IQueryable<AttendancePunch> query,
        Guid[] employeeIds,
        Guid[] branchIds,
        Guid[] departmentIds,
        Guid[] sectionIds)
    {
        if (employeeIds.Length > 0)
        {
            query = query.Where(p => employeeIds.Contains(p.EmployeeId));
        }

        if (branchIds.Length > 0)
        {
            query = query.Where(p =>
                (p.BranchId.HasValue && branchIds.Contains(p.BranchId.Value)) ||
                (!p.BranchId.HasValue &&
                 p.Employee != null &&
                 p.Employee.BranchId.HasValue &&
                 branchIds.Contains(p.Employee.BranchId.Value)));
        }

        if (departmentIds.Length > 0)
        {
            query = query.Where(p =>
                (p.DepartmentId.HasValue && departmentIds.Contains(p.DepartmentId.Value)) ||
                (!p.DepartmentId.HasValue &&
                 p.Employee != null &&
                 p.Employee.DepartmentId.HasValue &&
                 departmentIds.Contains(p.Employee.DepartmentId.Value)));
        }

        if (sectionIds.Length > 0)
        {
            query = query.Where(p =>
                (p.SectionId.HasValue && sectionIds.Contains(p.SectionId.Value)) ||
                (!p.SectionId.HasValue &&
                 p.Employee != null &&
                 p.Employee.SectionId.HasValue &&
                 sectionIds.Contains(p.Employee.SectionId.Value)));
        }

        return query;
    }

    public static IQueryable<Employee> Apply(
        IQueryable<Employee> query,
        Guid[] employeeIds,
        Guid[] branchIds,
        Guid[] departmentIds,
        Guid[] sectionIds)
    {
        if (employeeIds.Length > 0)
        {
            query = query.Where(e => employeeIds.Contains(e.Id));
        }

        if (branchIds.Length > 0)
        {
            query = query.Where(e =>
                e.BranchId.HasValue && branchIds.Contains(e.BranchId.Value));
        }

        if (departmentIds.Length > 0)
        {
            query = query.Where(e =>
                e.DepartmentId.HasValue && departmentIds.Contains(e.DepartmentId.Value));
        }

        if (sectionIds.Length > 0)
        {
            query = query.Where(e =>
                e.SectionId.HasValue && sectionIds.Contains(e.SectionId.Value));
        }

        return query;
    }
}
