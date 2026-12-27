using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Services;

internal static class DailyAttendanceLookups
{
    public static async Task<DailyAttendanceLookupsDto> BuildAsync(
        IApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var lifecycle = await EmployeeLifecycleLookups.BuildAsync(db, cancellationToken);

        var devices = await db.AttendanceDevices
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var locations = await db.AttendanceLocations
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var shifts = await db.Shifts
            .AsNoTracking()
            .OrderBy(x => x.StartTime)
            .ThenBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        return new DailyAttendanceLookupsDto(
            lifecycle.Employees,
            devices,
            locations,
            shifts,
            lifecycle.Branches,
            lifecycle.Departments,
            lifecycle.Sections);
    }
}
