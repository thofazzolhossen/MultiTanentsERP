using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal static class LeaveLookups
{
    public static async Task<LeaveLookupsDto> BuildAsync(
        IApplicationDbContext db,
        CancellationToken cancellationToken,
        bool configuredYearsOnly = false)
    {
        var lifecycle = await EmployeeLifecycleLookups.BuildAsync(db, cancellationToken);

        var leaveTypes = await db.LeaveTypes
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var policies = await db.LeavePolicies
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var currentYear = DateTime.UtcNow.Year;
        var leaveYearOptions = await db.LeaveYearSettings
            .AsNoTracking()
            .OrderByDescending(x => x.Year)
            .ThenBy(x => x.Name)
            .Select(x => new LeaveYearOptionDto(x.Year, x.Name, x.IsCurrent, x.IsClosed, x.IsActive))
            .ToListAsync(cancellationToken);
        var configuredYears = leaveYearOptions
            .Select(x => x.Year)
            .Distinct()
            .ToArray();
        var configuredCurrentYear = leaveYearOptions
            .Where(x => x.IsCurrent && x.IsActive)
            .OrderByDescending(x => x.Year)
            .Select(x => (int?)x.Year)
            .FirstOrDefault();
        var currentLeaveYear = configuredCurrentYear ??
            (configuredYearsOnly
                ? configuredYears.OrderByDescending(x => x).FirstOrDefault()
                : currentYear);
        var years = configuredYearsOnly
            ? configuredYears.OrderByDescending(x => x).ToArray()
            : Enumerable.Range(currentYear - 2, 5)
                .Concat(configuredYears)
                .Append(currentLeaveYear)
                .Distinct()
                .OrderByDescending(x => x)
                .ToArray();

        return new LeaveLookupsDto(
            lifecycle.Employees,
            leaveTypes,
            policies,
            lifecycle.Departments,
            lifecycle.Branches,
            lifecycle.Sections,
            years,
            currentLeaveYear,
            leaveYearOptions);
    }
}

internal static class LeavePolicyResolver
{
    public static LeavePolicy? Resolve(
        Guid leaveTypeId,
        DateTime fromDate,
        IReadOnlyList<LeavePolicy> policies)
    {
        var date = fromDate.Date;
        return policies
            .Where(p => p.IsActive &&
                        p.LeaveTypeId == leaveTypeId &&
                        p.EffectiveFrom.Date <= date)
            .OrderByDescending(p => p.IsDefault)
            .ThenByDescending(p => p.EffectiveFrom)
            .ThenBy(p => p.Name)
            .FirstOrDefault();
    }

    /// <summary>
    /// Stable date used to resolve the applicable annual leave policy for a leave year.
    /// </summary>
    public static DateTime YearAnchor(int leaveYear) => new(leaveYear, 12, 31);

    public static decimal ResolveAnnualEntitlement(
        Guid leaveTypeId,
        int leaveYear,
        IReadOnlyList<LeavePolicy> policies) =>
        Resolve(leaveTypeId, YearAnchor(leaveYear), policies)?.AnnualEntitlementDays ?? 0m;

    /// <summary>
    /// A leave policy applies to an employee when every organization value set on
    /// the policy matches the employee's current branch, department or section.
    /// Null policy values mean "All" and match every employee.
    /// </summary>
    public static bool IsApplicable(
        LeavePolicy policy,
        Guid? branchId,
        Guid? departmentId,
        Guid? sectionId) =>
        (!policy.BranchId.HasValue || (branchId.HasValue && policy.BranchId.Value == branchId.Value)) &&
        (!policy.DepartmentId.HasValue || (departmentId.HasValue && policy.DepartmentId.Value == departmentId.Value)) &&
        (!policy.SectionId.HasValue || (sectionId.HasValue && policy.SectionId.Value == sectionId.Value));

    public static bool IsApplicable(LeavePolicy policy, Employee employee) =>
        IsApplicable(policy, employee.BranchId, employee.DepartmentId, employee.SectionId);

    public static LeavePolicy? ResolveForEmployee(
        Guid leaveTypeId,
        DateTime fromDate,
        IReadOnlyList<LeavePolicy> policies,
        Guid? branchId,
        Guid? departmentId,
        Guid? sectionId)
    {
        var applicable = policies
            .Where(policy => IsApplicable(policy, branchId, departmentId, sectionId))
            .ToList();
        return Resolve(leaveTypeId, fromDate, applicable);
    }

    public static decimal ResolveAnnualEntitlementForEmployee(
        Guid leaveTypeId,
        int leaveYear,
        IReadOnlyList<LeavePolicy> policies,
        Guid? branchId,
        Guid? departmentId,
        Guid? sectionId) =>
        ResolveForEmployee(
            leaveTypeId,
            YearAnchor(leaveYear),
            policies,
            branchId,
            departmentId,
            sectionId)?.AnnualEntitlementDays ?? 0m;

    public static decimal ResolveAnnualEntitlementForEmployee(
        Guid leaveTypeId,
        int leaveYear,
        IReadOnlyList<LeavePolicy> policies,
        Employee employee) =>
        ResolveAnnualEntitlementForEmployee(
            leaveTypeId,
            leaveYear,
            policies,
            employee.BranchId,
            employee.DepartmentId,
            employee.SectionId);
}

internal sealed record LeaveBalanceSnapshot(
    decimal EntitlementDays,
    decimal OpeningDays,
    decimal AdjustmentDays,
    decimal AvailedDays,
    decimal RemainingDays);

internal static class LeaveBalanceCalculator
{
    public static async Task<decimal> GetRemainingAsync(
        IApplicationDbContext db,
        Guid employeeId,
        Guid leaveTypeId,
        int leaveYear,
        CancellationToken cancellationToken) =>
        (await GetSnapshotAsync(db, employeeId, leaveTypeId, leaveYear, cancellationToken)).RemainingDays;

    public static async Task<LeaveBalanceSnapshot> GetSnapshotAsync(
        IApplicationDbContext db,
        Guid employeeId,
        Guid leaveTypeId,
        int leaveYear,
        CancellationToken cancellationToken)
    {
        var employee = await db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == employeeId, cancellationToken);
        var policies = await db.LeavePolicies
            .AsNoTracking()
            .Where(x => x.LeaveTypeId == leaveTypeId)
            .ToListAsync(cancellationToken);
        var entitlement = employee is null
            ? 0m
            : LeavePolicyResolver.ResolveAnnualEntitlementForEmployee(leaveTypeId, leaveYear, policies, employee);

        var opening = await db.LeaveOpeningBalances
            .AsNoTracking()
            .Where(x => x.EmployeeId == employeeId && x.LeaveTypeId == leaveTypeId && x.LeaveYear == leaveYear)
            .SumAsync(x => (decimal?)x.OpeningDays, cancellationToken) ?? 0m;

        var availed = await db.LeaveApplications
            .AsNoTracking()
            .Where(x => x.EmployeeId == employeeId &&
                        x.LeaveTypeId == leaveTypeId &&
                        x.Status == LeaveStatusValues.Approved &&
                        x.FromDate.Year == leaveYear)
            .SumAsync(x => (decimal?)x.TotalDays, cancellationToken) ?? 0m;

        var adjustments = await db.LeaveAdjustments
            .AsNoTracking()
            .Where(x => x.EmployeeId == employeeId && x.LeaveTypeId == leaveTypeId && x.LeaveYear == leaveYear)
            .SumAsync(x => (decimal?)x.AdjustmentDays, cancellationToken) ?? 0m;

        var balanceAdjustments = await db.LeaveBalanceAdjustments
            .AsNoTracking()
            .Where(x => x.EmployeeId == employeeId && x.LeaveTypeId == leaveTypeId && x.LeaveYear == leaveYear)
            .Select(x => new { x.AdjustmentType, x.Days })
            .ToListAsync(cancellationToken);

        var balanceAdjustmentDelta = balanceAdjustments.Sum(x =>
            x.AdjustmentType == LeaveAdjustmentTypeValues.Deduct ? -x.Days : x.Days);

        var manualCorrections = await db.LeaveManualCorrections
            .AsNoTracking()
            .Where(x => x.EmployeeId == employeeId && x.LeaveTypeId == leaveTypeId && x.LeaveYear == leaveYear)
            .SumAsync(x => (decimal?)x.AdjustmentDays, cancellationToken) ?? 0m;

        var totalAdjustments = adjustments + balanceAdjustmentDelta + manualCorrections;
        return new LeaveBalanceSnapshot(
            entitlement,
            opening,
            totalAdjustments,
            availed,
            entitlement + opening + totalAdjustments - availed);
    }
}
