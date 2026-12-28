using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IDailyAttendanceService
{
    Task<IReadOnlyList<AttendanceRecordDto>> GetAllAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? employeeId = null,
        string? status = null,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<AttendanceRecordDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface IManualAttendanceService
{
    Task<IReadOnlyList<AttendanceRecordDto>> GetAllAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? employeeId = null,
        string? status = null,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<AttendanceRecordDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<AttendanceShiftPreviewDto> ResolveShiftAsync(
        Guid employeeId,
        DateTime date,
        CancellationToken cancellationToken = default);
    Task<AttendanceRecordDto> CreateAsync(AttendanceRecordRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, AttendanceRecordRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IAttendanceCorrectionService
{
    Task<IReadOnlyList<AttendanceRecordDto>> GetAllAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? employeeId = null,
        string? status = null,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default);
    Task<AttendanceRecordDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<AttendanceRecordDto> CorrectAsync(Guid id, AttendanceCorrectionRequest request, CancellationToken cancellationToken = default);
}

public interface IMissingAttendanceService
{
    Task<IReadOnlyList<MissingAttendanceDto>> GetMissingAsync(
        DateTime date,
        Guid? employeeId,
        string? missingType,
        CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<AttendanceRecordDto> CreateAsync(AttendanceRecordRequest request, CancellationToken cancellationToken = default);
}

public interface IAttendanceRegularizationService
{
    Task<IReadOnlyList<AttendanceRegularizationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        CancellationToken cancellationToken = default);
    Task<AttendanceRegularizationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<AttendanceRegularizationDto> CreateAsync(AttendanceRegularizationRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, AttendanceRegularizationRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IAttendanceApprovalService
{
    Task<IReadOnlyList<AttendanceRegularizationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        CancellationToken cancellationToken = default);
    Task<AttendanceRegularizationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<AttendanceRegularizationDto> ApproveAsync(Guid id, AttendanceDecisionRequest request, CancellationToken cancellationToken = default);
    Task<AttendanceRegularizationDto> RejectAsync(Guid id, AttendanceDecisionRequest request, CancellationToken cancellationToken = default);
}

public interface IEmployeeCheckInOutService
{
    Task<IReadOnlyList<AttendancePunchDto>> GetAllAsync(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        string? punchType,
        CancellationToken cancellationToken = default);
    Task<AttendancePunchDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<AttendancePunchDto> CreateAsync(AttendancePunchRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, AttendancePunchRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IBulkAttendanceService
{
    Task<BulkAttendanceResultDto> ProcessAsync(BulkAttendanceRequest request, CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface IAttendanceImportService
{
    Task<AttendanceImportResultDto> ImportAsync(
        Stream stream,
        string fileName,
        AttendanceImportRequest? organizationScope = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceImportBatchDto>> GetHistoryAsync(CancellationToken cancellationToken = default);
}

public interface IAttendanceDeviceLogService
{
    Task<IReadOnlyList<AttendanceDeviceLogDto>> GetAllAsync(
        Guid? deviceId,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);
    Task<AttendanceDeviceLogDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<AttendanceDeviceLogDto> CreateAsync(AttendanceDeviceLogRequest request, CancellationToken cancellationToken = default);
    Task<DeviceLogProcessResultDto> ProcessAsync(DeviceLogProcessRequest request, CancellationToken cancellationToken = default);
    Task<DeviceLogProcessResultDto> ProcessIdsAsync(
        IReadOnlyCollection<Guid> logIds,
        CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
