using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IOvertimeRequestService
{
    Task<IReadOnlyList<OvertimeRequestDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);
    Task<OvertimeRequestDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<OvertimeRequestDto> CreateAsync(OvertimeRequestRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, OvertimeRequestRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IOvertimeEntryService
{
    Task<IReadOnlyList<OvertimeEntryDto>> GetAllAsync(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);
    Task<OvertimeEntryDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<OvertimeEntryDto> CreateAsync(OvertimeEntryRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, OvertimeEntryRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IOvertimeApprovalService
{
    Task<IReadOnlyList<OvertimeRequestDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        CancellationToken cancellationToken = default);
    Task<OvertimeRequestDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<OvertimeRequestDto> ApproveAsync(Guid id, AttendanceDecisionRequest request, CancellationToken cancellationToken = default);
    Task<OvertimeRequestDto> RejectAsync(Guid id, AttendanceDecisionRequest request, CancellationToken cancellationToken = default);
}

public interface IOvertimeCalculationService
{
    Task<IReadOnlyList<OvertimeEntryDto>> GetAllAsync(
        DateTime? fromDate,
        DateTime? toDate,
        Guid? employeeId,
        CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<OvertimeCalculationResultDto> CalculateAsync(
        OvertimeCalculationRequest request,
        CancellationToken cancellationToken = default);
}

public interface IOvertimeSummaryService
{
    Task<IReadOnlyList<OvertimeSummaryDto>> GetSummaryAsync(
        DateTime? fromDate,
        DateTime? toDate,
        Guid? employeeId,
        CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface IOvertimeAdjustmentService
{
    Task<IReadOnlyList<OvertimeAdjustmentDto>> GetAllAsync(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OvertimeAdjustmentEntryOptionDto>> GetEntriesAsync(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<OvertimeAdjustmentDto> CreateAsync(OvertimeAdjustmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
