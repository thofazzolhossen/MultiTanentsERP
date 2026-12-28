using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface ILeaveSetupService
{
    Task<IReadOnlyList<LeaveTypeDto>> GetTypesAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeavePolicyDto>> GetPoliciesAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeavePolicyDto>> GetCarryForwardRulesAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeavePolicyDto>> GetEncashmentRulesAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeaveEntitlementDto>> GetEntitlementsAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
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

public interface ILeaveApprovalService
{
    Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveApplicationDto> ApproveAsync(Guid id, AttendanceDecisionRequest request, CancellationToken cancellationToken = default);
    Task<LeaveApplicationDto> RejectAsync(Guid id, AttendanceDecisionRequest request, CancellationToken cancellationToken = default);
}

public interface ILeaveTypeService
{
    Task<IReadOnlyList<LeaveTypeDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveTypeDto> CreateAsync(LeaveTypeRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveTypeRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeavePolicyService
{
    Task<IReadOnlyList<LeavePolicyDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeavePolicyDto> CreateAsync(LeavePolicyRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeavePolicyRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveEntitlementService
{
    Task<IReadOnlyList<LeaveEntitlementDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveEntitlementDto> CreateAsync(LeaveEntitlementRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveEntitlementRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveCarryForwardRuleService
{
    Task<IReadOnlyList<LeaveCarryForwardRuleDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveCarryForwardRuleDto> CreateAsync(LeaveCarryForwardRuleRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveCarryForwardRuleRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveEncashmentRuleService
{
    Task<IReadOnlyList<LeaveEncashmentRuleDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveEncashmentRuleDto> CreateAsync(LeaveEncashmentRuleRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveEncashmentRuleRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveOpeningBalanceService
{
    Task<IReadOnlyList<LeaveOpeningBalanceDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveOpeningBalanceDto> CreateAsync(LeaveOpeningBalanceRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveOpeningBalanceRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveYearSettingService
{
    Task<IReadOnlyList<LeaveYearSettingDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveYearSettingDto> CreateAsync(LeaveYearSettingRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveYearSettingRequest request, CancellationToken cancellationToken = default);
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
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveApplicationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveApplicationDto> CreateAsync(LeaveApplicationRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveApplicationRequest request, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveDayTypeService
{
    Task<IReadOnlyList<LeaveDayTypeDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveDayTypeDto> CreateAsync(LeaveDayTypeRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveDayTypeRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveReasonService
{
    Task<IReadOnlyList<LeaveReasonDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveReasonDto> CreateAsync(LeaveReasonRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveReasonRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveSupportingDocumentService
{
    Task<IReadOnlyList<LeaveSupportingDocumentDto>> GetAllAsync(
        Guid? leaveApplicationId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveSupportingDocumentDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LeaveSupportingDocumentLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveSupportingDocumentDto> CreateAsync(LeaveSupportingDocumentRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveSupportingDocumentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeavePendingApplicationService
{
    Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveApplicationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveApproveRejectService
{
    Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveApplicationDto> ApproveAsync(Guid id, LeaveDecisionRequest request, CancellationToken cancellationToken = default);
    Task<LeaveApplicationDto> RejectAsync(Guid id, LeaveDecisionRequest request, CancellationToken cancellationToken = default);
}

public interface ILeaveApprovalLevelService
{
    Task<IReadOnlyList<LeaveApprovalLevelDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveApprovalLevelDto> CreateAsync(LeaveApprovalLevelRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeaveApprovalLevelRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveAdjustmentService
{
    Task<IReadOnlyList<LeaveAdjustmentDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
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
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface ILeaveEmployeeBalanceService
{
    Task<IReadOnlyList<EmployeeLeaveBalanceDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? departmentId,
        Guid? branchId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface ILeaveBalanceSummaryService
{
    Task<IReadOnlyList<LeaveBalanceDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid? departmentId,
        Guid? branchId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveBalanceTotalsDto> GetTotalsAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid? departmentId,
        Guid? branchId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface ILeaveCompanyDepartmentBalanceService
{
    Task<IReadOnlyList<CompanyDepartmentLeaveBalanceDto>> GetAllAsync(
        int? leaveYear,
        Guid? branchId,
        Guid? departmentId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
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
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface ILeaveEmployeeHistoryService
{
    Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        DateTime? fromDate,
        DateTime? toDate,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface ILeaveHistoryStatusService
{
    Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        DateTime? fromDate,
        DateTime? toDate,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveHistoryStatusSummaryDto> GetSummaryAsync(
        Guid? employeeId,
        Guid? leaveTypeId,
        DateTime? fromDate,
        DateTime? toDate,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface ILeavePreviousRecordsService
{
    Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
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
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface ILeaveBalanceAdjustmentService
{
    Task<IReadOnlyList<LeaveBalanceAdjustmentDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        string? adjustmentType,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveBalanceAdjustmentDto> CreateAsync(
        LeaveBalanceAdjustmentRequest request,
        CancellationToken cancellationToken = default);
    Task UpdateAsync(
        Guid id,
        LeaveBalanceAdjustmentRequest request,
        CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveManualCorrectionService
{
    Task<IReadOnlyList<LeaveManualCorrectionDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<LeaveManualCorrectionDto> CreateAsync(
        LeaveManualCorrectionRequest request,
        CancellationToken cancellationToken = default);
    Task UpdateAsync(
        Guid id,
        LeaveManualCorrectionRequest request,
        CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveAdjustmentReasonService
{
    Task<IReadOnlyList<LeaveAdjustmentReasonDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<LeaveAdjustmentReasonDto> CreateAsync(
        LeaveAdjustmentReasonRequest request,
        CancellationToken cancellationToken = default);
    Task UpdateAsync(
        Guid id,
        LeaveAdjustmentReasonRequest request,
        CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
