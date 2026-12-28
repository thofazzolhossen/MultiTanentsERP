using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal static class LeaveLookups
{
    public static async Task<LeaveLookupsDto> BuildAsync(
        IApplicationDbContext db,
        CancellationToken cancellationToken)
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
        var years = Enumerable.Range(currentYear - 2, 5)
            .Reverse()
            .ToArray();

        return new LeaveLookupsDto(
            lifecycle.Employees,
            leaveTypes,
            policies,
            lifecycle.Departments,
            lifecycle.Branches,
            lifecycle.Sections,
            years);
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
}

internal static class LeaveBalanceCalculator
{
    public static async Task<decimal> GetRemainingAsync(
        IApplicationDbContext db,
        Guid employeeId,
        Guid leaveTypeId,
        int leaveYear,
        CancellationToken cancellationToken)
    {
        var entitlement = await db.LeaveEntitlements
            .AsNoTracking()
            .Where(x => x.EmployeeId == employeeId && x.LeaveTypeId == leaveTypeId && x.LeaveYear == leaveYear)
            .SumAsync(x => (decimal?)x.EntitledDays, cancellationToken) ?? 0m;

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

        return entitlement + opening + adjustments + balanceAdjustmentDelta + manualCorrections - availed;
    }
}
