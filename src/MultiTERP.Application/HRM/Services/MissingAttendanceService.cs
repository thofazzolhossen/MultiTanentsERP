using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;

namespace MultiTERP.Application.HRM.Services;

public sealed class MissingAttendanceService : IMissingAttendanceService
{
    private readonly IApplicationDbContext _db;
    private readonly IManualAttendanceService _manual;

    public MissingAttendanceService(
        IApplicationDbContext db,
        IManualAttendanceService manual)
    {
        _db = db;
        _manual = manual;
    }

    public async Task<IReadOnlyList<MissingAttendanceDto>> GetMissingAsync(
        DateTime date,
        Guid? employeeId,
        string? missingType,
        CancellationToken cancellationToken = default)
    {
        var targetDate = date.Date;
        if (targetDate == default)
        {
            targetDate = DateTime.UtcNow.Date;
        }

        var employeesQuery = _db.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Where(e => e.IsActive && e.JoinedOn.Date <= targetDate &&
                        (e.TerminationDate == null || e.TerminationDate.Value.Date >= targetDate));

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            employeesQuery = employeesQuery.Where(e => e.Id == employeeId.Value);
        }

        var employees = await employeesQuery
            .OrderBy(e => e.EmployeeNo)
            .ToListAsync(cancellationToken);

        var employeeIds = employees.Select(e => e.Id).ToList();

        var records = await _db.AttendanceRecords
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(e => e!.Department)
            .Where(x => x.AttendanceDate == targetDate)
            .ToListAsync(cancellationToken);

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            records = records.Where(x => x.EmployeeId == employeeId.Value).ToList();
        }

        var recordByEmployee = records
            .GroupBy(x => x.EmployeeId)
            .ToDictionary(g => g.Key, g => g.First());

        var result = new List<MissingAttendanceDto>();

        foreach (var employee in employees)
        {
            if (recordByEmployee.TryGetValue(employee.Id, out var record))
            {
                var missing = ResolveMissingType(record);
                if (missing is null)
                {
                    continue;
                }

                if (!MatchesFilter(missingType, missing))
                {
                    continue;
                }

                result.Add(record.ToMissingDto(missing));
            }
            else
            {
                if (!MatchesFilter(missingType, "NoRecord"))
                {
                    continue;
                }

                result.Add(new MissingAttendanceDto(
                    null,
                    employee.Id,
                    employee.EmployeeNo,
                    DailyAttendanceMappings.EmployeeFullName(employee),
                    employee.Department?.Name,
                    targetDate,
                    null,
                    null,
                    AttendanceStatusValues.Absent,
                    "NoRecord",
                    false));
            }
        }

        return result
            .OrderBy(x => x.EmployeeNo)
            .ToList();
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        _manual.GetLookupsAsync(cancellationToken);

    public Task<AttendanceRecordDto> CreateAsync(
        AttendanceRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.AttendanceDate.Date == default)
        {
            throw new ValidationAppException("Select the attendance date.");
        }

        return _manual.CreateAsync(request, cancellationToken);
    }

    private static string? ResolveMissingType(Domain.HRM.Entities.AttendanceRecord record)
    {
        if (record.Status == AttendanceStatusValues.MissingCheckIn)
        {
            return "MissingCheckIn";
        }

        if (record.Status == AttendanceStatusValues.MissingCheckOut)
        {
            return "MissingCheckOut";
        }

        if (record.Status is AttendanceStatusValues.Leave or AttendanceStatusValues.Holiday or
            AttendanceStatusValues.WeeklyOff or AttendanceStatusValues.Absent or
            AttendanceStatusValues.OutOfOffice)
        {
            return null;
        }

        if (!record.CheckInTime.HasValue && !record.CheckOutTime.HasValue)
        {
            return "MissingCheckIn";
        }

        if (!record.CheckInTime.HasValue)
        {
            return "MissingCheckIn";
        }

        if (!record.CheckOutTime.HasValue)
        {
            return "MissingCheckOut";
        }

        return null;
    }

    private static bool MatchesFilter(string? filter, string actual)
    {
        if (string.IsNullOrWhiteSpace(filter) ||
            string.Equals(filter.Trim(), "All", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return string.Equals(filter.Trim(), actual, StringComparison.OrdinalIgnoreCase);
    }
}
