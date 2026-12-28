using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveEmployeeHistoryService : ILeaveEmployeeHistoryService
{
    private readonly ILeaveHistoryService _history;

    public LeaveEmployeeHistoryService(ILeaveHistoryService history)
    {
        _history = history;
    }

    public Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        DateTime? fromDate,
        DateTime? toDate,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default) =>
        _history.GetAllAsync(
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

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        _history.GetLookupsAsync(cancellationToken);
}
