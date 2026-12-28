using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveBalanceService : ILeaveBalanceService
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public LeaveBalanceService(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveBalanceDto>> GetBalancesAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid? departmentId,
        Guid? branchId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var year = leaveYear ?? _clock.UtcNow.Year;

        var employeeQuery = _db.Employees
            .AsNoTracking()
            .Include(x => x.Department)
            .Include(x => x.Branch)
            .AsQueryable();

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            employeeQuery = employeeQuery.Where(x => x.Id == employeeId.Value);
        }

        if (departmentId.HasValue && departmentId.Value != Guid.Empty)
        {
            employeeQuery = employeeQuery.Where(x => x.DepartmentId == departmentId.Value);
        }

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            employeeQuery = employeeQuery.Where(x => x.BranchId == branchId.Value);
        }

        employeeQuery = OrganizationScopeFilter.Apply(
            employeeQuery,
            OrganizationScopeFilter.Combine(branchId, branchIds),
            OrganizationScopeFilter.Combine(departmentId, departmentIds),
            sectionIds,
            OrganizationScopeFilter.Combine(employeeId, employeeIds));

        var employees = await employeeQuery
            .OrderBy(x => x.EmployeeNo)
            .ToListAsync(cancellationToken);

        var typeQuery = _db.LeaveTypes.AsNoTracking().AsQueryable();
        if (leaveTypeId.HasValue && leaveTypeId.Value != Guid.Empty)
        {
            typeQuery = typeQuery.Where(x => x.Id == leaveTypeId.Value);
        }
        var leaveTypes = await typeQuery.OrderBy(x => x.Name).ToListAsync(cancellationToken);

        if (employees.Count == 0 || leaveTypes.Count == 0)
        {
            return [];
        }

        var employeeIdSet = employees.Select(x => x.Id).ToHashSet();
        var leaveTypeIds = leaveTypes.Select(x => x.Id).ToHashSet();

        var entitlements = await _db.LeaveEntitlements
            .AsNoTracking()
            .Where(x => x.LeaveYear == year)
            .ToListAsync(cancellationToken);

        var openings = await _db.LeaveOpeningBalances
            .AsNoTracking()
            .Where(x => x.LeaveYear == year)
            .ToListAsync(cancellationToken);

        var applications = await _db.LeaveApplications
            .AsNoTracking()
            .Where(x => x.Status == LeaveStatusValues.Approved && x.FromDate.Year == year)
            .ToListAsync(cancellationToken);

        var adjustments = await _db.LeaveAdjustments
            .AsNoTracking()
            .Where(x => x.LeaveYear == year)
            .ToListAsync(cancellationToken);

        var balanceAdjustments = await _db.LeaveBalanceAdjustments
            .AsNoTracking()
            .Where(x => x.LeaveYear == year)
            .ToListAsync(cancellationToken);

        var manualCorrections = await _db.LeaveManualCorrections
            .AsNoTracking()
            .Where(x => x.LeaveYear == year)
            .ToListAsync(cancellationToken);

        var entitlementLookup = entitlements
            .Where(x => employeeIdSet.Contains(x.EmployeeId) && leaveTypeIds.Contains(x.LeaveTypeId))
            .GroupBy(x => (x.EmployeeId, x.LeaveTypeId))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.EntitledDays));

        var openingLookup = openings
            .Where(x => employeeIdSet.Contains(x.EmployeeId) && leaveTypeIds.Contains(x.LeaveTypeId))
            .GroupBy(x => (x.EmployeeId, x.LeaveTypeId))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.OpeningDays));

        var availedLookup = applications
            .Where(x => employeeIdSet.Contains(x.EmployeeId) && leaveTypeIds.Contains(x.LeaveTypeId))
            .GroupBy(x => (x.EmployeeId, x.LeaveTypeId))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.TotalDays));

        var adjustmentLookup = new Dictionary<(Guid EmployeeId, Guid LeaveTypeId), decimal>();
        void AddAdjustment(Guid adjustmentEmployeeId, Guid adjustmentLeaveTypeId, decimal delta)
        {
            if (!employeeIdSet.Contains(adjustmentEmployeeId) || !leaveTypeIds.Contains(adjustmentLeaveTypeId))
            {
                return;
            }

            var adjustmentKey = (adjustmentEmployeeId, adjustmentLeaveTypeId);
            adjustmentLookup[adjustmentKey] = adjustmentLookup.TryGetValue(adjustmentKey, out var existing)
                ? existing + delta
                : delta;
        }

        foreach (var adjustmentRow in adjustments)
        {
            AddAdjustment(adjustmentRow.EmployeeId, adjustmentRow.LeaveTypeId, adjustmentRow.AdjustmentDays);
        }

        foreach (var balanceAdjustmentRow in balanceAdjustments)
        {
            var delta = balanceAdjustmentRow.AdjustmentType == LeaveAdjustmentTypeValues.Deduct
                ? -balanceAdjustmentRow.Days
                : balanceAdjustmentRow.Days;
            AddAdjustment(balanceAdjustmentRow.EmployeeId, balanceAdjustmentRow.LeaveTypeId, delta);
        }

        foreach (var correctionRow in manualCorrections)
        {
            AddAdjustment(correctionRow.EmployeeId, correctionRow.LeaveTypeId, correctionRow.AdjustmentDays);
        }

        var rows = new List<LeaveBalanceDto>();
        foreach (var employee in employees)
        {
            foreach (var leaveType in leaveTypes)
            {
                var key = (employee.Id, leaveType.Id);
                var entitlement = entitlementLookup.TryGetValue(key, out var e) ? e : 0m;
                var opening = openingLookup.TryGetValue(key, out var o) ? o : 0m;
                var availed = availedLookup.TryGetValue(key, out var a) ? a : 0m;
                var adjustment = adjustmentLookup.TryGetValue(key, out var adj) ? adj : 0m;

                if (entitlement == 0m && opening == 0m && availed == 0m && adjustment == 0m)
                {
                    continue;
                }

                var allocated = entitlement + opening;
                rows.Add(new LeaveBalanceDto(
                    employee.Id,
                    employee.EmployeeNo,
                    LeaveMappings.EmployeeName(employee),
                    employee.Department?.Name,
                    employee.Branch?.Name,
                    leaveType.Id,
                    leaveType.Name,
                    year,
                    allocated,
                    availed,
                    adjustment,
                    allocated + adjustment - availed));
            }
        }

        return rows;
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);
}

public sealed class LeaveHistoryService : ILeaveHistoryService
{
    private readonly IApplicationDbContext _db;

    public LeaveHistoryService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        DateTime? fromDate,
        DateTime? toDate,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.LeaveApplications
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.LeaveType)
            .Include(x => x.LeavePolicy)
            .Include(x => x.Approvals)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) &&
            !string.Equals(status.Trim(), "All", StringComparison.OrdinalIgnoreCase) &&
            LeaveStatusValues.TryCanonicalize(status, out var canonicalStatus))
        {
            query = query.Where(x => x.Status == canonicalStatus);
        }

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        }

        if (leaveTypeId.HasValue && leaveTypeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.LeaveTypeId == leaveTypeId.Value);
        }

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            query = query.Where(x => x.ToDate >= from);
        }

        if (toDate.HasValue)
        {
            var to = toDate.Value.Date;
            query = query.Where(x => x.FromDate <= to);
        }

        query = OrganizationScopeFilter.Apply(
            query,
            branchIds,
            departmentIds,
            sectionIds,
            OrganizationScopeFilter.Combine(employeeId, employeeIds));

        var rows = await query
            .OrderByDescending(x => x.FromDate)
            .ThenByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);
}
