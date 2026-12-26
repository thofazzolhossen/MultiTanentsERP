using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IAttendancePolicyService
{
    Task<IReadOnlyList<AttendancePolicyDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<AttendancePolicyDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AttendancePolicyDto> CreateAsync(AttendancePolicyRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, AttendancePolicyRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IShiftScheduleService
{
    Task<IReadOnlyList<ShiftScheduleDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ShiftScheduleDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<ShiftScheduleDto> CreateAsync(ShiftScheduleRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, ShiftScheduleRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IEmployeeShiftAssignmentService
{
    Task<IReadOnlyList<EmployeeShiftAssignmentDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<EmployeeShiftAssignmentDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeShiftAssignmentDto> CreateAsync(EmployeeShiftAssignmentRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeeShiftAssignmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IShiftRotationService
{
    Task<IReadOnlyList<ShiftRotationDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ShiftRotationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<ShiftRotationDto> CreateAsync(ShiftRotationRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, ShiftRotationRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IWeeklyOffSetupService
{
    Task<IReadOnlyList<WeeklyOffSetupDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<WeeklyOffSetupDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<WeeklyOffSetupDto> CreateAsync(WeeklyOffSetupRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, WeeklyOffSetupRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IHolidayCalendarService
{
    Task<IReadOnlyList<HolidayCalendarDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<HolidayCalendarDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<HolidayCalendarDto> CreateAsync(HolidayCalendarRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, HolidayCalendarRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IGraceTimeSetupService
{
    Task<IReadOnlyList<GraceTimeSetupDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<GraceTimeSetupDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GraceTimeSetupDto> CreateAsync(GraceTimeSetupRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, GraceTimeSetupRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IOfficeTimeSetupService
{
    Task<IReadOnlyList<OfficeTimeSetupDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<OfficeTimeSetupDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<OfficeTimeSetupDto> CreateAsync(OfficeTimeSetupRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, OfficeTimeSetupRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILateEarlyOutPolicyService
{
    Task<IReadOnlyList<LateEarlyOutPolicyDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LateEarlyOutPolicyDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LateEarlyOutPolicyDto> CreateAsync(LateEarlyOutPolicyRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LateEarlyOutPolicyRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IOvertimePolicyService
{
    Task<IReadOnlyList<OvertimePolicyDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<OvertimePolicyDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<OvertimePolicyDto> CreateAsync(OvertimePolicyRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, OvertimePolicyRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IAttendanceDeviceSetupService
{
    Task<IReadOnlyList<AttendanceDeviceSetupDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<AttendanceDeviceSetupDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AttendanceDeviceSetupDto> CreateAsync(AttendanceDeviceSetupRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, AttendanceDeviceSetupRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IAttendanceLocationSetupService
{
    Task<IReadOnlyList<AttendanceLocationSetupDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<AttendanceLocationSetupDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AttendanceLocationSetupDto> CreateAsync(AttendanceLocationSetupRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, AttendanceLocationSetupRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
