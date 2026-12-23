using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Services;

internal static class AttendanceLookups
{
    public static async Task<AttendanceLookupsDto> BuildAsync(
        IApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var shifts = await db.Shifts
            .AsNoTracking()
            .OrderBy(s => s.StartTime)
            .ThenBy(s => s.Name)
            .Select(s => new HrmOptionDto(s.Id, s.Name, s.Code))
            .ToListAsync(cancellationToken);

        var schedules = await db.ShiftSchedules
            .AsNoTracking()
            .OrderBy(s => s.Title)
            .Select(s => new HrmOptionDto(
                s.Id,
                s.Title + (s.Shift != null ? " (" + s.Shift.Name + ")" : string.Empty),
                s.Shift != null ? s.Shift.Code : null))
            .ToListAsync(cancellationToken);

        var employeeLookups = await EmployeeLifecycleLookups.BuildAsync(db, cancellationToken);

        return new AttendanceLookupsDto(shifts, employeeLookups.Employees, schedules);
    }
}
