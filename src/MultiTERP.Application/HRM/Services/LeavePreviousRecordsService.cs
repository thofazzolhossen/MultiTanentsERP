using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeavePreviousRecordsService : ILeavePreviousRecordsService
{
    private readonly ILeaveHistoryService _history;
    private readonly IDateTimeProvider _clock;

    public LeavePreviousRecordsService(ILeaveHistoryService history, IDateTimeProvider clock)
    {
        _history = history;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        int? leaveYear,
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
        var rows = await _history.GetAllAsync(
            status,
            employeeId,
            leaveTypeId,
            fromDate,
            toDate,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);

        if (leaveYear.HasValue && leaveYear.Value > 0)
        {
            return rows.Where(x => x.FromDate.Year == leaveYear.Value).ToList();
        }

        var currentYear = _clock.UtcNow.Year;
        return rows.Where(x => x.FromDate.Year < currentYear).ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        _history.GetLookupsAsync(cancellationToken);
}
