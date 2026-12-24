using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface ILeaveSetupService
{
    Task<IReadOnlyList<LeaveTypeDto>> GetTypesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeavePolicyDto>> GetPoliciesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeavePolicyDto>> GetCarryForwardRulesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeavePolicyDto>> GetEncashmentRulesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeaveEntitlementDto>> GetEntitlementsAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);

    Task<LeaveTypeDto> CreateTypeAsync(LeaveTypeRequest request, CancellationToken cancellationToken = default);
    Task UpdateTypeAsync(Guid id, LeaveTypeRequest request, CancellationToken cancellationToken = default);
    Task DeleteTypeAsync(Guid id, CancellationToken cancellationToken = default);

    Task<LeavePolicyDto> CreatePolicyAsync(LeavePolicyRequest request, CancellationToken cancellationToken = default);
    Task UpdatePolicyAsync(Guid id, LeavePolicyRequest request, CancellationToken cancellationToken = default);
    Task DeletePolicyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<LeaveEntitlementDto> CreateEntitlementAsync(LeaveEntitlementRequest request, CancellationToken cancellationToken = default);
    Task UpdateEntitlementAsync(Guid id, LeaveEntitlementRequest request, CancellationToken cancellationToken = default);
    Task DeleteEntitlementAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveOpeningBalanceService
{
    Task<IReadOnlyList<LeaveOpeningBalanceDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveOpeningBalanceDto> CreateAsync(LeaveOpeningBalanceRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveOpeningBalanceRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveApplicationService
{
    Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);
    Task<LeaveApplicationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveApplicationDto> CreateAsync(LeaveApplicationRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveApplicationRequest request, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveApprovalService
{
    Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveApplicationDto> ApproveAsync(Guid id, AttendanceDecisionRequest request, CancellationToken cancellationToken = default);
    Task<LeaveApplicationDto> RejectAsync(Guid id, AttendanceDecisionRequest request, CancellationToken cancellationToken = default);
}

public interface ILeaveAdjustmentService
{
    Task<IReadOnlyList<LeaveAdjustmentDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveAdjustmentDto> CreateAsync(LeaveAdjustmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveBalanceService
{
    Task<IReadOnlyList<LeaveBalanceDto>> GetBalancesAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid? departmentId,
        Guid? branchId,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface ILeaveHistoryService
{
    Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}
