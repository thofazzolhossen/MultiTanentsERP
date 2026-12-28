using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveCompanyDepartmentBalanceService : ILeaveCompanyDepartmentBalanceService
{
    private readonly ILeaveBalanceService _balances;

    public LeaveCompanyDepartmentBalanceService(ILeaveBalanceService balances)
    {
        _balances = balances;
    }

    public async Task<IReadOnlyList<CompanyDepartmentLeaveBalanceDto>> GetAllAsync(
        int? leaveYear,
        Guid? branchId,
        Guid? departmentId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await _balances.GetBalancesAsync(
            leaveYear,
            null,
            leaveTypeId,
            departmentId,
            branchId,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds,
            cancellationToken);

        return rows
            .GroupBy(x => (
                Company: string.IsNullOrWhiteSpace(x.BranchName) ? "Unassigned company" : x.BranchName.Trim(),
                Department: string.IsNullOrWhiteSpace(x.DepartmentName) ? null : x.DepartmentName.Trim()))
            .Select(group => new CompanyDepartmentLeaveBalanceDto(
                group.Key.Company,
                group.Key.Department,
                group.Select(x => x.EmployeeId).Distinct().Count(),
                group.Select(x => x.LeaveTypeId).Distinct().Count(),
                group.Sum(x => x.AllocatedDays),
                group.Sum(x => x.AvailedDays),
                group.Sum(x => x.AdjustmentDays),
                group.Sum(x => x.RemainingDays)))
            .OrderBy(x => x.CompanyName)
            .ThenBy(x => x.DepartmentName)
            .ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        _balances.GetLookupsAsync(cancellationToken);
}
