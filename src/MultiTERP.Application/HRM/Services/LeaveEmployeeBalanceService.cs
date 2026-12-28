using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveEmployeeBalanceService : ILeaveEmployeeBalanceService
{
    private readonly ILeaveBalanceService _balances;
    private readonly IDateTimeProvider _clock;

    public LeaveEmployeeBalanceService(ILeaveBalanceService balances, IDateTimeProvider clock)
    {
        _balances = balances;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeLeaveBalanceDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? departmentId,
        Guid? branchId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var year = leaveYear ?? _clock.UtcNow.Year;
        var rows = await _balances.GetBalancesAsync(
            year,
            employeeId,
            null,
            departmentId,
            branchId,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);

        return rows
            .GroupBy(x => x.EmployeeId)
            .Select(group =>
            {
                var first = group.First();
                return new EmployeeLeaveBalanceDto(
                    first.EmployeeId,
                    first.EmployeeNo,
                    first.EmployeeName,
                    first.DepartmentName,
                    first.BranchName,
                    year,
                    group.Select(x => x.LeaveTypeId).Distinct().Count(),
                    group.Sum(x => x.AllocatedDays),
                    group.Sum(x => x.AvailedDays),
                    group.Sum(x => x.AdjustmentDays),
                    group.Sum(x => x.RemainingDays));
            })
            .OrderBy(x => x.EmployeeNo)
            .ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        _balances.GetLookupsAsync(cancellationToken);
}
