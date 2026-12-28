using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

/// <summary>
/// Shared org-unit filters for attendance queries. New rows filter on the
/// branch/department/section snapshot saved with the attendance row; legacy
/// rows without a snapshot fall back to the employee's current assignment.
/// </summary>
internal static class AttendanceOrgFilter
{
    public static Guid[] CleanIds(IEnumerable<Guid>? ids) => OrganizationScopeFilter.CleanIds(ids);

    public static IQueryable<AttendanceRecord> Apply(
        IQueryable<AttendanceRecord> query,
        Guid[] employeeIds,
        Guid[] branchIds,
        Guid[] departmentIds,
        Guid[] sectionIds) =>
        OrganizationScopeFilter.Apply(query, branchIds, departmentIds, sectionIds, employeeIds);

    public static IQueryable<AttendancePunch> Apply(
        IQueryable<AttendancePunch> query,
        Guid[] employeeIds,
        Guid[] branchIds,
        Guid[] departmentIds,
        Guid[] sectionIds) =>
        OrganizationScopeFilter.Apply(query, branchIds, departmentIds, sectionIds, employeeIds);

    public static IQueryable<Employee> Apply(
        IQueryable<Employee> query,
        Guid[] employeeIds,
        Guid[] branchIds,
        Guid[] departmentIds,
        Guid[] sectionIds) =>
        OrganizationScopeFilter.Apply(query, branchIds, departmentIds, sectionIds, employeeIds);
}
