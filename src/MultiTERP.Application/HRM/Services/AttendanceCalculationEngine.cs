using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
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

    public static int CalculateOvertimeMinutes(int workMinutes, AttendanceTimingRule timing)
    {
        if (!timing.OvertimeEnabled || workMinutes <= 0)
        {
            return 0;
        }

        var standardMinutes = (int)Math.Round(timing.StandardWorkHours * 60m);
        var overtime = workMinutes - standardMinutes - Math.Max(0, timing.OvertimeAfterMinutes);
        if (overtime <= 0)
        {
            return 0;
        }

        if (timing.OvertimeMinimumMinutes > 0 && overtime < timing.OvertimeMinimumMinutes)
        {
            return 0;
        }

        if (timing.OvertimeRoundingMinutes > 0)
        {
            overtime = (overtime / timing.OvertimeRoundingMinutes) * timing.OvertimeRoundingMinutes;
        }

        if (timing.OvertimeMaxMinutes > 0)
        {
            overtime = Math.Min(overtime, timing.OvertimeMaxMinutes);
        }

        return Math.Max(0, overtime);
    }

    public static AttendanceTimeEvaluation EvaluateTimes(
        DateTime date,
        DateTime? checkIn,
        DateTime? checkOut,
        AttendanceTimingRule timing)
    {
        var workMinutes = 0;
        var derivedStatus = AttendanceStatusValues.Absent;

        if (checkIn.HasValue && checkOut.HasValue)
        {
            if (checkOut.Value > checkIn.Value)
            {
                var total = (int)Math.Round((checkOut.Value - checkIn.Value).TotalMinutes) -
                    Math.Max(0, timing.BreakMinutes);
                workMinutes = Math.Max(0, total);
            }

            var halfDayMinutes = (int)Math.Round(timing.HalfDayHours * 60m);
            derivedStatus = workMinutes <= 0
                ? AttendanceStatusValues.Absent
                : workMinutes >= halfDayMinutes
                    ? AttendanceStatusValues.Present
                    : AttendanceStatusValues.HalfDay;
        }
        else if (checkIn.HasValue)
        {
            derivedStatus = AttendanceStatusValues.MissingCheckOut;
        }
        else if (checkOut.HasValue)
        {
            derivedStatus = AttendanceStatusValues.MissingCheckIn;
        }

        var isLate = checkIn.HasValue &&
            timing.ShiftStart.HasValue &&
            checkIn.Value > timing.ShiftStart.Value.AddMinutes(timing.LateGraceMinutes);
        var isEarlyOut = checkOut.HasValue &&
            timing.ShiftEnd.HasValue &&
            checkOut.Value < timing.ShiftEnd.Value.AddMinutes(-timing.EarlyGraceMinutes);

        return new AttendanceTimeEvaluation(
            workMinutes,
            CalculateOvertimeMinutes(workMinutes, timing),
            isLate,
            isEarlyOut,
            derivedStatus);
    }

    public static AttendanceCalculationResult EvaluateTimes(
        DateTime date,
        DateTime? checkIn,
        DateTime? checkOut,
        AttendanceTimingRule timing,
        string status)
    {
        var evaluation = EvaluateTimes(date, checkIn, checkOut, timing);
        return new AttendanceCalculationResult(
            status,
            checkIn,
            checkOut,
            evaluation.WorkMinutes,
            evaluation.OvertimeMinutes,
            evaluation.IsLate,
            evaluation.IsEarlyOut);
    }

    public static AttendanceCalculationResult Calculate(
        DateTime date,
        IReadOnlyList<AttendancePunch> punches,
        AttendanceTimingRule timing,
        bool isWeeklyOff,
        bool isHoliday)
    {
        var dayStart = date.Date;
        var windowStart = timing.ShiftStart.HasValue
            ? timing.ShiftStart.Value.AddHours(-2)
            : dayStart;
        var windowEnd = timing.ShiftEnd.HasValue
            ? timing.ShiftEnd.Value.AddHours(4)
            : dayStart.AddDays(1);

        var ordered = punches
            .Where(p => p.PunchTime >= windowStart && p.PunchTime <= windowEnd)
            .OrderBy(p => p.PunchTime)
            .ToList();

        if (ordered.Count == 0)
        {
            if (isHoliday)
            {
                return new AttendanceCalculationResult(
                    AttendanceStatusValues.Holiday, null, null, 0, 0, false, false);
            }

            if (isWeeklyOff)
            {
                return new AttendanceCalculationResult(
                    AttendanceStatusValues.WeeklyOff, null, null, 0, 0, false, false);
            }

            return new AttendanceCalculationResult(
                AttendanceStatusValues.Absent, null, null, 0, 0, false, false);
        }

        var checkIn = ordered[0].PunchTime;
        if (ordered.Count == 1)
        {
            var singleEvaluation = EvaluateTimes(date, checkIn, null, timing);
            return new AttendanceCalculationResult(
                AttendanceStatusValues.MissingCheckOut,
                checkIn,
                null,
                0,
                0,
                singleEvaluation.IsLate,
                false);
        }

        var checkOut = ordered[^1].PunchTime;
        var evaluation = EvaluateTimes(date, checkIn, checkOut, timing);
        return new AttendanceCalculationResult(
            evaluation.DerivedStatus,
            checkIn,
            checkOut,
            evaluation.WorkMinutes,
            evaluation.OvertimeMinutes,
            evaluation.IsLate,
            evaluation.IsEarlyOut);
    }
}
