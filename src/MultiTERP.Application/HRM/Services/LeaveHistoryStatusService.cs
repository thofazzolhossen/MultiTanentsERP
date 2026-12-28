using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveHistoryStatusService : ILeaveHistoryStatusService
{
    private static readonly string[] ClosedStatuses =
    [
        LeaveStatusValues.Approved,
        LeaveStatusValues.Rejected,
        LeaveStatusValues.Cancelled
    ];

    private readonly ILeaveHistoryService _history;

    public LeaveHistoryStatusService(ILeaveHistoryService history)
    {
        _history = history;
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
        if (!string.IsNullOrWhiteSpace(status) &&
            !string.Equals(status.Trim(), "All", StringComparison.OrdinalIgnoreCase))
        {
            if (LeaveStatusValues.TryCanonicalize(status, out var canonical) &&
                ClosedStatuses.Contains(canonical))
            {
                return await _history.GetAllAsync(
                    canonical,
                    employeeId,
                    leaveTypeId,
                    fromDate,
                    toDate,
                    branchIds,
                    departmentIds,
                    sectionIds,
                    employeeIds,
                    cancellationToken);
            }

            return [];
        }

        var rows = new List<LeaveApplicationDto>();
        foreach (var closedStatus in ClosedStatuses)
        {
            var group = await _history.GetAllAsync(
                closedStatus,
                employeeId,
                leaveTypeId,
                fromDate,
                toDate,
                branchIds,
                departmentIds,
                sectionIds,
                employeeIds,
                cancellationToken);
            rows.AddRange(group);
        }

        return rows
            .OrderByDescending(x => x.FromDate)
            .ThenByDescending(x => x.CreationTime)
            .ToList();
    }

    public async Task<LeaveHistoryStatusSummaryDto> GetSummaryAsync(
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
        var approved = await _history.GetAllAsync(
            LeaveStatusValues.Approved,
            employeeId,
            leaveTypeId,
            fromDate,
            toDate,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);
        var rejected = await _history.GetAllAsync(
            LeaveStatusValues.Rejected,
            employeeId,
            leaveTypeId,
            fromDate,
            toDate,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);
        var cancelled = await _history.GetAllAsync(
            LeaveStatusValues.Cancelled,
            employeeId,
            leaveTypeId,
            fromDate,
            toDate,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);

        return new LeaveHistoryStatusSummaryDto(
            approved.Count,
            rejected.Count,
            cancelled.Count,
            approved.Sum(x => x.TotalDays),
            rejected.Sum(x => x.TotalDays),
            cancelled.Sum(x => x.TotalDays));
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        _history.GetLookupsAsync(cancellationToken);
}
