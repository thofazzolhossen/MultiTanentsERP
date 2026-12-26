using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal sealed record AttendanceTimingRule(
    DateTime? ShiftStart,
    DateTime? ShiftEnd,
    int BreakMinutes,
    int LateGraceMinutes,
    int EarlyGraceMinutes,
    decimal StandardWorkHours,
    decimal HalfDayHours,
    bool OvertimeEnabled,
    int OvertimeAfterMinutes,
    int OvertimeMinimumMinutes,
    int OvertimeRoundingMinutes,
    int OvertimeMaxMinutes,
    string TimingSource);

internal sealed record AttendanceTimeEvaluation(
    int WorkMinutes,
    int OvertimeMinutes,
    bool IsLate,
    bool IsEarlyOut,
    string DerivedStatus);

/// <summary>
/// Tenant-scoped timing inputs (shift schedules, attendance policies, grace and
/// overtime policy rules plus Office Time Setup fallback) loaded once per
/// operation and resolved per employee/day.
/// </summary>
internal sealed class AttendanceTimingCatalog
{
    private static readonly TimeSpan DefaultOfficeStart = new(9, 0, 0);
    private static readonly TimeSpan DefaultOfficeEnd = new(18, 0, 0);

    public AttendanceTimingCatalog(
        AttendancePolicy? defaultPolicy,
        IReadOnlyList<GraceTimeSetup> graceSetups,
        IReadOnlyList<LateEarlyOutPolicy> lateEarlyOutPolicies,
        IReadOnlyList<OvertimePolicy> overtimePolicies,
        IReadOnlyList<OfficeTimeSetup> officeTimeSetups)
    {
        DefaultPolicy = defaultPolicy;
        GraceSetups = graceSetups;
        LateEarlyOutPolicies = lateEarlyOutPolicies;
        OvertimePolicies = overtimePolicies;
        OfficeTimeSetups = officeTimeSetups;
    }

    public AttendancePolicy? DefaultPolicy { get; }
    public IReadOnlyList<GraceTimeSetup> GraceSetups { get; }
    public IReadOnlyList<LateEarlyOutPolicy> LateEarlyOutPolicies { get; }
    public IReadOnlyList<OvertimePolicy> OvertimePolicies { get; }
    public IReadOnlyList<OfficeTimeSetup> OfficeTimeSetups { get; }

    public static async Task<AttendanceTimingCatalog> LoadAsync(
        IApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var defaultPolicy = await AttendanceCalculationEngine.GetDefaultPolicyAsync(db, cancellationToken);
        var graceSetups = await db.GraceTimeSetups
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken);
        var lateEarlyOutPolicies = await db.LateEarlyOutPolicies
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken);
        var overtimePolicies = await db.OvertimePolicies
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.IsDefault)
            .ThenByDescending(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken);
        var officeTimeSetups = await db.OfficeTimeSetups
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return new AttendanceTimingCatalog(
            defaultPolicy,
            graceSetups,
            lateEarlyOutPolicies,
            overtimePolicies,
            officeTimeSetups);
    }

    public AttendanceTimingRule Resolve(DateTime date, Shift? shift, ShiftSchedule? schedule)
    {
        var day = date.Date;
        var office = shift is null ? OfficeTimeSetups.FirstOrDefault() : null;
        var policy = DefaultPolicy;
        var lateEarlyOut = LateEarlyOutPolicies.FirstOrDefault();
        var overtimePolicy = OvertimePolicies.FirstOrDefault();
        var effectiveGraceSetups = GraceSetups
            .Where(x => x.EffectiveFrom.Date <= day)
            .ToList();
        var lateGraceSetup = effectiveGraceSetups.FirstOrDefault(x =>
            string.Equals(x.GraceType, "LateArrival", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(x.GraceType, "Both", StringComparison.OrdinalIgnoreCase));
        var earlyGraceSetup = effectiveGraceSetups.FirstOrDefault(x =>
            string.Equals(x.GraceType, "EarlyLeaving", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(x.GraceType, "Both", StringComparison.OrdinalIgnoreCase));

        TimeSpan startTime;
        TimeSpan endTime;
        string timingSource;
        if (shift is not null)
        {
            startTime = shift.StartTime;
            endTime = shift.EndTime;
            timingSource = "Shift";
        }
        else if (office is not null)
        {
            startTime = office.StartTime;
            endTime = office.EndTime;
            timingSource = "OfficeTime";
        }
        else
        {
            startTime = DefaultOfficeStart;
            endTime = DefaultOfficeEnd;
            timingSource = "OfficeTimeDefault";
        }

        var shiftStart = day + startTime;
        var shiftEnd = endTime <= startTime
            ? day.AddDays(1) + endTime
            : day + endTime;

        var breakMinutes = Math.Max(0, schedule?.BreakMinutes ?? office?.BreakMinutes ?? 0);
        var standardWorkHours = schedule?.WorkingHours ?? policy?.StandardWorkHours ?? office?.StandardWorkHours ?? 8m;
        if (standardWorkHours <= 0)
        {
            standardWorkHours = 8m;
        }

        var halfDayHours = policy?.HalfDayHours ?? office?.HalfDayHours ?? (standardWorkHours / 2m);
        if (halfDayHours <= 0)
        {
            halfDayHours = standardWorkHours / 2m;
        }

        var lateGraceMinutes = Math.Max(0,
            lateGraceSetup?.GraceMinutes
            ?? schedule?.GraceMinutes
            ?? policy?.LateGraceMinutes
            ?? lateEarlyOut?.LateAfterMinutes
            ?? 0);
        var earlyGraceMinutes = Math.Max(0,
            earlyGraceSetup?.GraceMinutes
            ?? policy?.EarlyLeavingGraceMinutes
            ?? lateEarlyOut?.EarlyOutBeforeMinutes
            ?? 0);

        var overtimeEnabled = policy is not null
            ? policy.OvertimeEnabled
            : overtimePolicy is not null || office?.OvertimeEnabled == true;
        int? scheduleOvertimeAfter = schedule is { OvertimeAfterMinutes: > 0 }
            ? schedule.OvertimeAfterMinutes
            : null;
        int? officeOvertimeAfter = office is { OvertimeAfterMinutes: > 0 }
            ? office.OvertimeAfterMinutes
            : null;
        var overtimeAfterMinutes = Math.Max(0,
            scheduleOvertimeAfter
            ?? policy?.OvertimeAfterMinutes
            ?? officeOvertimeAfter
            ?? 0);

        return new AttendanceTimingRule(
            shiftStart,
            shiftEnd,
            breakMinutes,
            lateGraceMinutes,
            earlyGraceMinutes,
            standardWorkHours,
            halfDayHours,
            overtimeEnabled,
            overtimeAfterMinutes,
            Math.Max(0, overtimePolicy?.MinimumMinutes ?? 0),
            Math.Max(0, overtimePolicy?.RoundingMinutes ?? 0),
            Math.Max(0, overtimePolicy?.MaxMinutesPerDay ?? 0),
            timingSource);
    }

    /// <summary>
    /// Resolves timing synchronously from preloaded entities (used by batch
    /// processors that already loaded shifts/schedules for a date range).
    /// </summary>
    public AttendanceTimingRule ResolveForShift(
        DateTime date,
        Shift? shift,
        ShiftSchedule? schedule) => Resolve(date, shift, schedule);
}

internal static class AttendanceTimingResolver
{
    public static async Task<AttendanceTimingRule> ResolveForEmployeeAsync(
        IApplicationDbContext db,
        Employee employee,
        DateTime date,
        AttendanceTimingCatalog catalog,
        CancellationToken cancellationToken)
    {
        var day = date.Date;

        var assignment = await db.EmployeeShiftAssignments
            .AsNoTracking()
            .Where(x => x.EmployeeId == employee.Id &&
                        x.IsActive &&
                        x.EffectiveFrom.Date <= day &&
                        (x.EffectiveTo == null || x.EffectiveTo.Value.Date >= day))
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);

        var shiftId = assignment?.ShiftId ?? employee.ShiftId;
        var shift = shiftId.HasValue
            ? await db.Shifts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == shiftId.Value, cancellationToken)
            : null;

        ShiftSchedule? schedule = null;
        if (assignment?.ShiftScheduleId is Guid scheduleId)
        {
            schedule = await db.ShiftSchedules
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == scheduleId, cancellationToken);
        }
        else if (shiftId.HasValue)
        {
            schedule = await db.ShiftSchedules
                .AsNoTracking()
                .Where(x => x.ShiftId == shiftId.Value &&
                            x.IsActive &&
                            x.EffectiveFrom.Date <= day &&
                            (x.EffectiveTo == null || x.EffectiveTo.Value.Date >= day))
                .OrderByDescending(x => x.EffectiveFrom)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return catalog.Resolve(day, shift, schedule);
    }
}
