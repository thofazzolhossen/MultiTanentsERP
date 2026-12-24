using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;

namespace MultiTERP.Application.HRM.Services;

public sealed class OvertimeSummaryService : IOvertimeSummaryService
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public OvertimeSummaryService(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<OvertimeSummaryDto>> GetSummaryAsync(
        DateTime? fromDate,
        DateTime? toDate,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var today = _clock.UtcNow.Date;
        var to = (toDate ?? today).Date;
        var from = (fromDate ?? to.AddDays(-30)).Date;
        if (to < from)
        {
            (from, to) = (to, from);
        }

        var query = _db.OvertimeEntries
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Where(x => x.OvertimeDate >= from && x.OvertimeDate <= to);

        var adjustmentQuery = _db.OvertimeAdjustments
            .AsNoTracking()
            .Where(x => x.OvertimeDate >= from && x.OvertimeDate <= to);

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.EmployeeId == employeeId.Value);
            adjustmentQuery = adjustmentQuery.Where(x => x.EmployeeId == employeeId.Value);
        }

        var entries = await query
            .OrderBy(x => x.OvertimeDate)
            .ToListAsync(cancellationToken);

        var adjustmentTotals = await adjustmentQuery
            .GroupBy(x => x.EmployeeId)
            .Select(group => new
            {
                EmployeeId = group.Key,
                Total = group.Sum(x => x.AdjustmentMinutes)
            })
            .ToDictionaryAsync(x => x.EmployeeId, x => x.Total, cancellationToken);

        var summaries = entries
            .GroupBy(x => x.EmployeeId)
            .Select(group =>
            {
                var first = group.First();
                var payable = group.Sum(x => x.IsCalculated ? x.PayableMinutes : 0);
                var employee = first.Employee;
                var name = employee is null
                    ? string.Empty
                    : string.Join(
                        " ",
                        new[] { employee.FirstName, employee.MiddleName, employee.LastName }
                            .Where(part => !string.IsNullOrWhiteSpace(part)));

                return new OvertimeSummaryDto(
                    group.Key,
                    employee?.EmployeeNo ?? string.Empty,
                    name,
                    employee?.Department?.Name,
                    group.Count(),
                    group.Sum(x => x.Minutes),
                    adjustmentTotals.TryGetValue(group.Key, out var adjusted) ? adjusted : 0,
                    payable,
                    Math.Round(payable / 60m, 2),
                    group.Count(x => !x.IsCalculated),
                    group.Max(x => (DateTime?)x.OvertimeDate));
            })
            .OrderBy(x => x.EmployeeName)
            .ThenBy(x => x.EmployeeNo)
            .ToList();

        return summaries;
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);
}
