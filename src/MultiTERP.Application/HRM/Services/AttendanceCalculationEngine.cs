using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal sealed record AttendanceCalculationResult(
    string Status,
    DateTime? CheckInTime,
    DateTime? CheckOutTime,
    int WorkMinutes,
    int OvertimeMinutes,
    bool IsLate,
    bool IsEarlyOut);

internal static class AttendanceCalculationEngine
{
    public static Task<AttendancePolicy?> GetDefaultPolicyAsync(
        IApplicationDbContext db,
        CancellationToken cancellationToken) =>
        db.AttendancePolicies
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.IsDefault)
            .FirstOrDefaultAsync(cancellationToken);

    public static void ComputeWork(
        DateTime? checkIn,
        DateTime? checkOut,
        AttendancePolicy? policy,
        out int workMinutes,
        out int overtimeMinutes)
    {
        workMinutes = 0;
        overtimeMinutes = 0;

        if (!checkIn.HasValue || !checkOut.HasValue || checkOut.Value <= checkIn.Value)
        {
            return;
        }

        var total = (int)Math.Round((checkOut.Value - checkIn.Value).TotalMinutes);
        if (total < 0)
        {
            total = 0;
        }

        workMinutes = total;
        var standardMinutes = (int)Math.Round((policy?.StandardWorkHours ?? 8m) * 60m);

        if (policy is null)
        {
            overtimeMinutes = Math.Max(0, total - standardMinutes);
        }
        else if (policy.OvertimeEnabled)
        {
            overtimeMinutes = Math.Max(0, total - standardMinutes - Math.Max(0, policy.OvertimeAfterMinutes));
        }
    }

    public static AttendanceCalculationResult Calculate(
        DateTime date,
        IReadOnlyList<AttendancePunch> punches,
        Shift? shift,
        ShiftSchedule? schedule,
        AttendancePolicy? policy,
        bool isWeeklyOff,
        bool isHoliday)
    {
        var dayStart = date.Date;
        DateTime? shiftStart = null;
        DateTime? shiftEnd = null;

        if (shift is not null)
        {
            shiftStart = dayStart + shift.StartTime;
            shiftEnd = shift.EndTime <= shift.StartTime
                ? dayStart.AddDays(1) + shift.EndTime
                : dayStart + shift.EndTime;
        }

        var windowStart = shiftStart.HasValue ? shiftStart.Value.AddHours(-2) : dayStart;
        var windowEnd = shiftEnd.HasValue ? shiftEnd.Value.AddHours(4) : dayStart.AddDays(1);

        var ordered = punches
            .Where(p => p.PunchTime >= windowStart && p.PunchTime <= windowEnd)
            .OrderBy(p => p.PunchTime)
            .ToList();

        if (ordered.Count == 0)
        {
            if (isHoliday)
            {
                return new AttendanceCalculationResult("Holiday", null, null, 0, 0, false, false);
            }

            if (isWeeklyOff)
            {
                return new AttendanceCalculationResult("WeeklyOff", null, null, 0, 0, false, false);
            }

            return new AttendanceCalculationResult("Absent", null, null, 0, 0, false, false);
        }

        var checkIn = ordered[0].PunchTime;
        if (ordered.Count == 1)
        {
            return new AttendanceCalculationResult("MissingCheckOut", checkIn, null, 0, 0, false, false);
        }

        var checkOut = ordered[^1].PunchTime;
        var breakMinutes = Math.Max(0, schedule?.BreakMinutes ?? 0);
        var total = (int)Math.Round((checkOut - checkIn).TotalMinutes) - breakMinutes;
        if (total < 0)
        {
            total = 0;
        }

        var standardHours = schedule?.WorkingHours ?? policy?.StandardWorkHours ?? 8m;
        var standardMinutes = (int)Math.Round(standardHours * 60m);
        var halfDayHours = policy?.HalfDayHours ?? (standardHours / 2m);
        var halfDayMinutes = (int)Math.Round(halfDayHours * 60m);

        var overtime = 0;
        if (policy is null)
        {
            overtime = Math.Max(0, total - standardMinutes);
        }
        else if (policy.OvertimeEnabled)
        {
            overtime = Math.Max(0, total - standardMinutes - Math.Max(0, policy.OvertimeAfterMinutes));
        }

        var status = total <= 0
            ? "Absent"
            : total >= halfDayMinutes ? "Present" : "HalfDay";

        var graceMinutes = Math.Max(0, schedule?.GraceMinutes ?? policy?.LateGraceMinutes ?? 0);
        var earlyGraceMinutes = Math.Max(0, policy?.EarlyLeavingGraceMinutes ?? 0);
        var isLate = shiftStart.HasValue && checkIn > shiftStart.Value.AddMinutes(graceMinutes);
        var isEarlyOut = shiftEnd.HasValue && checkOut < shiftEnd.Value.AddMinutes(-earlyGraceMinutes);

        return new AttendanceCalculationResult(
            status,
            checkIn,
            checkOut,
            total,
            overtime,
            isLate,
            isEarlyOut);
    }
}
