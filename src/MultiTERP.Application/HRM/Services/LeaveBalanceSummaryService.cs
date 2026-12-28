using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveBalanceSummaryService : ILeaveBalanceSummaryService
{
    private readonly ILeaveBalanceService _balances;

    public LeaveBalanceSummaryService(ILeaveBalanceService balances)
    {
        _balances = balances;
    }

    public Task<IReadOnlyList<LeaveBalanceDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid? departmentId,
        Guid? branchId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default) =>
        _balances.GetBalancesAsync(
            leaveYear,
            employeeId,
            leaveTypeId,
            departmentId,
            branchId,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);

    public async Task<LeaveBalanceTotalsDto> GetTotalsAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid? departmentId,
        Guid? branchId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await GetAllAsync(
            leaveYear,
            employeeId,
            leaveTypeId,
            departmentId,
            branchId,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);

        return new LeaveBalanceTotalsDto(
            rows.Select(x => x.EmployeeId).Distinct().Count(),
            rows.Count,
            rows.Sum(x => x.AllocatedDays),
            rows.Sum(x => x.AvailedDays),
            rows.Sum(x => x.AdjustmentDays),
            rows.Sum(x => x.RemainingDays));
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        _balances.GetLookupsAsync(cancellationToken);
}
