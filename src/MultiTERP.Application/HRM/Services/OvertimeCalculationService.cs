using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal static class OvertimeCalculationEngine
{
    public static OvertimePolicy? ResolvePolicy(
        IReadOnlyList<OvertimePolicy> policies,
        DateTime overtimeDate,
        string overtimeType)
    {
        var date = overtimeDate.Date;
        var candidates = policies
            .Where(p => p.IsActive &&
                        p.EffectiveFrom.Date <= date &&
                        (string.Equals(p.OvertimeType, overtimeType, StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(p.OvertimeType, "All", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (candidates.Count == 0)
        {
            return null;
        }

        return candidates
            .OrderByDescending(p => string.Equals(p.OvertimeType, overtimeType, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(p => p.IsDefault)
            .ThenByDescending(p => p.EffectiveFrom)
            .ThenBy(p => p.MinimumMinutes)
            .First();
    }

    public static void Compute(
        int rawMinutes,
        OvertimePolicy? policy,
        out int payableMinutes,
        out decimal rateMultiplier)
    {
        rateMultiplier = policy?.RateMultiplier ?? 1m;

        if (rawMinutes <= 0)
        {
            payableMinutes = 0;
            return;
        }

        if (policy is null)
        {
            payableMinutes = rawMinutes;
            return;
        }

        if (rawMinutes < policy.MinimumMinutes)
        {
            payableMinutes = 0;
            return;
        }

        var increment = policy.RoundingMinutes > 1 ? policy.RoundingMinutes : 1;
        var rounded = (int)Math.Round(rawMinutes / (double)increment, MidpointRounding.AwayFromZero) * increment;
        if (policy.MaxMinutesPerDay > 0)
        {
            rounded = Math.Min(rounded, policy.MaxMinutesPerDay);
        }

        payableMinutes = Math.Max(0, rounded);
    }
}

public sealed class OvertimeCalculationService : IOvertimeCalculationService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public OvertimeCalculationService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<OvertimeEntryDto>> GetAllAsync(
        DateTime? fromDate,
        DateTime? toDate,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var query = _db.OvertimeEntries
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Policy)
            .AsQueryable();

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        }

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            query = query.Where(x => x.OvertimeDate >= from);
        }

        if (toDate.HasValue)
        {
            var to = toDate.Value.Date;
            query = query.Where(x => x.OvertimeDate <= to);
        }

        var rows = await query
            .OrderByDescending(x => x.OvertimeDate)
            .ThenBy(x => x.EmployeeId)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<OvertimeCalculationResultDto> CalculateAsync(
        OvertimeCalculationRequest request,
        CancellationToken cancellationToken = default)
    {
        var from = request.FromDate.Date;
        var to = request.ToDate.Date;

        if (from == default || to == default)
        {
            throw new ValidationAppException("Select the calculation date range.");
        }

        if (to < from)
        {
            throw new ValidationAppException("The to date cannot be before the from date.");
        }

        if ((to - from).TotalDays > 366)
        {
            throw new ValidationAppException("Calculate at most 366 days at a time.");
        }

        var query = _db.OvertimeEntries
            .Where(x => x.OvertimeDate >= from && x.OvertimeDate <= to);

        if (request.EmployeeId.HasValue && request.EmployeeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.EmployeeId == request.EmployeeId.Value);
        }

        var entries = await query
            .OrderBy(x => x.OvertimeDate)
            .ThenBy(x => x.EmployeeId)
            .ToListAsync(cancellationToken);

        if (entries.Count == 0)
        {
            return new OvertimeCalculationResultDto(
                0,
                0,
                0,
                0,
                0m,
                "No overtime entries matched the selected filters.");
        }

        var policies = await _db.OvertimePolicies
            .AsNoTracking()
            .Where(x => x.IsActive)
            .ToListAsync(cancellationToken);

        var now = _clock.UtcNow;
        var updated = 0;
        var totalMinutes = 0;
        var totalPayableMinutes = 0;

        foreach (var entry in entries)
        {
            var policy = OvertimeCalculationEngine.ResolvePolicy(policies, entry.OvertimeDate, entry.OvertimeType);
            OvertimeCalculationEngine.Compute(entry.Minutes, policy, out var payable, out var multiplier);

            var changed = !entry.IsCalculated ||
                          entry.PayableMinutes != payable ||
                          entry.RateMultiplier != multiplier ||
                          entry.PolicyId != policy?.Id;

            entry.IsCalculated = true;
            entry.PayableMinutes = payable;
            entry.RateMultiplier = multiplier;
            entry.PolicyId = policy?.Id;
            entry.CalculatedAt = now;

            if (changed)
            {
                entry.LastModificationTime = now;
                entry.LastModifierId = _currentUser.UserId;
                entry.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                updated++;
            }

            totalMinutes += entry.Minutes;
            totalPayableMinutes += payable;
        }

        await _db.SaveChangesAsync(cancellationToken);
        var hours = Math.Round(totalPayableMinutes / 60m, 2);

        return new OvertimeCalculationResultDto(
            entries.Count,
            updated,
            totalMinutes,
            totalPayableMinutes,
            hours,
            $"Calculated {entries.Count} overtime entry(ies): {totalPayableMinutes} payable minute(s).");
    }
}
