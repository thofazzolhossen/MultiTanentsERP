using System.Linq.Expressions;
using System.Reflection;
using MultiTERP.Domain.Common;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

/// <summary>
/// Shared organization-scope query filtering for HRM grids.
/// Rows are filtered on their saved branch/department/section snapshot and,
/// for employee-linked rows without a snapshot, fall back to the linked
/// employee's current assignment.
/// </summary>
public static class OrganizationScopeFilter
{
    public static Guid[] CleanIds(IEnumerable<Guid>? ids) =>
        (ids ?? [])
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();

    public static Guid[] Combine(Guid? id, Guid[]? ids)
    {
        var combined = CleanIds(ids).ToList();
        if (id.HasValue && id.Value != Guid.Empty && !combined.Contains(id.Value))
        {
            combined.Add(id.Value);
        }

        return combined.ToArray();
    }

    public static IQueryable<T> Apply<T>(
        IQueryable<T> query,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds = null)
        where T : class, IOrganizationScoped
    {
        var branches = CleanIds(branchIds);
        var departments = CleanIds(departmentIds);
        var sections = CleanIds(sectionIds);
        var employees = CleanIds(employeeIds);

        if (employees.Length > 0)
        {
            if (typeof(T).GetProperty("EmployeeId", BindingFlags.Public | BindingFlags.Instance) is not null)
            {
                query = query.Where(BuildPropertyContains<T>("EmployeeId", employees));
            }
            else if (typeof(T).GetProperty("LeaveApplication", BindingFlags.Public | BindingFlags.Instance) is not null)
            {
                query = query.Where(BuildLeaveApplicationEmployeePredicate<T>(employees));
            }
        }

        if (branches.Length > 0)
        {
            query = query.Where(BuildScopePredicate<T>("BranchId", branches));
        }

        if (departments.Length > 0)
        {
            query = query.Where(BuildScopePredicate<T>("DepartmentId", departments));
        }

        if (sections.Length > 0)
        {
            query = query.Where(BuildScopePredicate<T>("SectionId", sections));
        }

        return query;
    }

    public static IQueryable<Employee> Apply(
        IQueryable<Employee> query,
        Guid[]? branchIds,
        Guid[]? departmentIds,
        Guid[]? sectionIds,
        Guid[]? employeeIds = null)
    {
        var branches = CleanIds(branchIds);
        var departments = CleanIds(departmentIds);
        var sections = CleanIds(sectionIds);
        var employees = CleanIds(employeeIds);

        if (employees.Length > 0)
        {
            query = query.Where(e => employees.Contains(e.Id));
        }

        if (branches.Length > 0)
        {
            query = query.Where(e => e.BranchId.HasValue && branches.Contains(e.BranchId.Value));
        }

        if (departments.Length > 0)
        {
            query = query.Where(e => e.DepartmentId.HasValue && departments.Contains(e.DepartmentId.Value));
        }

        if (sections.Length > 0)
        {
            query = query.Where(e => e.SectionId.HasValue && sections.Contains(e.SectionId.Value));
        }

        return query;
    }

    private static Expression<Func<T, bool>> BuildPropertyContains<T>(string propertyName, Guid[] ids)
    {
        var parameter = Expression.Parameter(typeof(T), "x");
        var property = Expression.Property(parameter, typeof(T).GetProperty(propertyName)!);
        return Expression.Lambda<Func<T, bool>>(BuildContains(ids, property), parameter);
    }

    private static Expression<Func<T, bool>> BuildLeaveApplicationEmployeePredicate<T>(Guid[] ids)
    {
        var parameter = Expression.Parameter(typeof(T), "x");
        var applicationAccess = Expression.Property(
            parameter,
            typeof(T).GetProperty("LeaveApplication", BindingFlags.Public | BindingFlags.Instance)!);
        var applicationNotNull = Expression.NotEqual(
            applicationAccess,
            Expression.Constant(null, applicationAccess.Type));
        var employeeIdAccess = Expression.Property(applicationAccess, "EmployeeId");
        var predicate = Expression.AndAlso(
            applicationNotNull,
            BuildContains(ids, employeeIdAccess));
        return Expression.Lambda<Func<T, bool>>(predicate, parameter);
    }

    private static Expression<Func<T, bool>> BuildScopePredicate<T>(string propertyName, Guid[] ids)
    {
        var parameter = Expression.Parameter(typeof(T), "x");
        var property = typeof(T).GetProperty(propertyName)!;

        // Snapshot match: x.BranchId.HasValue && ids.Contains(x.BranchId.Value)
        var snapshotValue = Expression.Property(parameter, property);
        var snapshotHasValue = Expression.Property(snapshotValue, nameof(Nullable<Guid>.HasValue));
        var snapshotMatch = Expression.AndAlso(
            snapshotHasValue,
            BuildContains(ids, Expression.Property(snapshotValue, nameof(Nullable<Guid>.Value))));

        // Leave Setup records can be stored with an "All" scope (null), which
        // applies to every branch/department/section filter.
        if (typeof(IAllowGlobalOrganizationScope).IsAssignableFrom(typeof(T)))
        {
            return Expression.Lambda<Func<T, bool>>(
                Expression.OrElse(Expression.Not(snapshotHasValue), snapshotMatch),
                parameter);
        }

        var employeeProperty = typeof(T).GetProperty("Employee", BindingFlags.Public | BindingFlags.Instance);
        if (employeeProperty is null)
        {
            return Expression.Lambda<Func<T, bool>>(snapshotMatch, parameter);
        }

        // Legacy fallback: !x.BranchId.HasValue && x.Employee != null &&
        // x.Employee.BranchId.HasValue && ids.Contains(x.Employee.BranchId.Value)
        var employeeScopeProperty = employeeProperty.PropertyType.GetProperty(
            propertyName,
            BindingFlags.Public | BindingFlags.Instance);
        if (employeeScopeProperty is null)
        {
            return Expression.Lambda<Func<T, bool>>(snapshotMatch, parameter);
        }

        var employeeAccess = Expression.Property(parameter, employeeProperty);
        var employeeNotNull = Expression.NotEqual(employeeAccess, Expression.Constant(null, employeeProperty.PropertyType));
        var employeeValue = Expression.Property(employeeAccess, employeeScopeProperty);
        var employeeHasValue = Expression.Property(employeeValue, nameof(Nullable<Guid>.HasValue));
        var fallbackMatch = Expression.AndAlso(
            Expression.Not(snapshotHasValue),
            Expression.AndAlso(
                employeeNotNull,
                Expression.AndAlso(
                    employeeHasValue,
                    BuildContains(ids, Expression.Property(employeeValue, nameof(Nullable<Guid>.Value))))));

        return Expression.Lambda<Func<T, bool>>(Expression.OrElse(snapshotMatch, fallbackMatch), parameter);
    }

    private static Expression BuildContains(Guid[] ids, Expression value) =>
        Expression.Call(
            typeof(Enumerable),
            nameof(Enumerable.Contains),
            [typeof(Guid)],
            Expression.Constant(ids, typeof(Guid[])),
            value);
}
