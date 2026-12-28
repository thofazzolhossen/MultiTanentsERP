using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

/// <summary>
/// Lists unmatched and failed device punches and lets an operator assign an
/// employee to a punch, optionally saving the biometric mapping for future
/// punches, then reprocesses it through the standard device log pipeline.
/// </summary>
public sealed class AttendancePunchQueueService : IAttendancePunchQueueService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAttendanceDeviceLogService _logs;

    public AttendancePunchQueueService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        IAttendanceDeviceLogService logs)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _logs = logs;
    }

    public async Task<IReadOnlyList<UnmatchedPunchDto>> GetQueueAsync(
        Guid? deviceId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _db.AttendanceDeviceLogs
            .AsNoTracking()
            .Include(x => x.Device)
            .Where(x => !x.IsProcessed &&
                        (x.ProcessStatus == "Pending" || x.ProcessStatus == "Failed"));

        if (deviceId.HasValue && deviceId.Value != Guid.Empty)
        {
            query = query.Where(x => x.DeviceId == deviceId.Value);
        }

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            query = query.Where(x => x.PunchTime >= from);
        }

        if (toDate.HasValue)
        {
            var to = toDate.Value.Date.AddDays(1);
            query = query.Where(x => x.PunchTime < to);
        }

        var logs = await query
            .OrderByDescending(x => x.PunchTime)
            .ToListAsync(cancellationToken);

        if (logs.Count == 0)
        {
            return [];
        }

        var employees = await _db.Employees.AsNoTracking().ToListAsync(cancellationToken);
        var mappings = await _db.EmployeeBiometricMappings.AsNoTracking().ToListAsync(cancellationToken);
        var employeesById = employees.ToDictionary(x => x.Id);
        var employeesByNo = AttendanceDeviceLogMatching.BuildByEmployeeNo(employees);
        var employeesByBiometric = AttendanceDeviceLogMatching.BuildByBiometricId(mappings, employeesById);

        var rows = new List<UnmatchedPunchDto>();
        foreach (var log in logs)
        {
            var employee = AttendanceDeviceLogMatching.Resolve(
                log, employeesById, employeesByNo, employeesByBiometric);
            var isFailed = string.Equals(log.ProcessStatus, "Failed", StringComparison.OrdinalIgnoreCase);

            // Pending logs that already resolve to an employee are not part of
            // the unmatched queue; they simply await normal processing.
            if (employee is not null && !isFailed)
            {
                continue;
            }

            var queueReason = isFailed ? "Failed" : "Unmatched";
            rows.Add(new UnmatchedPunchDto(
                log.Id,
                log.DeviceId,
                log.Device?.Name,
                log.BiometricId,
                log.EmployeeNo,
                log.PunchTime,
                log.PunchType,
                log.ProcessStatus,
                queueReason,
                log.ErrorMessage,
                log.RawData,
                log.Remarks,
                log.CreationTime));
        }

        return rows;
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<AssignUnmatchedPunchResultDto> AssignAndReprocessAsync(
        Guid logId,
        AssignUnmatchedPunchRequest request,
        CancellationToken cancellationToken = default)
    {
        var log = await _db.AttendanceDeviceLogs
            .FirstOrDefaultAsync(x => x.Id == logId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceDeviceLog), logId);

        if (log.IsProcessed)
        {
            throw new ValidationAppException("This punch has already been processed.");
        }

        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");

        var now = _clock.UtcNow;
        var mappingSaved = false;
        var biometricId = string.IsNullOrWhiteSpace(log.BiometricId) ? null : log.BiometricId.Trim();

        if (request.SaveBiometricMapping && biometricId is not null)
        {
            var normalized = biometricId.ToLowerInvariant();
            var existing = await _db.EmployeeBiometricMappings
                .FirstOrDefaultAsync(x => x.BiometricId.ToLower() == normalized, cancellationToken);

            if (existing is not null && existing.EmployeeId != employee.Id)
            {
                throw new ValidationAppException(
                    $"Biometric ID '{biometricId}' is already mapped to another employee. " +
                    "Uncheck save mapping or update the mapping first.");
            }

            if (existing is null)
            {
                var mapping = new EmployeeBiometricMapping
                {
                    TenantId = _currentUser.TenantId ?? Guid.Empty,
                    EmployeeId = employee.Id,
                    BranchId = employee.BranchId,
                    DepartmentId = employee.DepartmentId,
                    SectionId = employee.SectionId,
                    BiometricId = biometricId,
                    Remarks = "Saved from unmatched punch queue.",
                    CreationTime = now,
                    CreatorId = _currentUser.UserId,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                };
                _db.EmployeeBiometricMappings.Add(mapping);
                mappingSaved = true;
            }
        }

        log.BranchId = employee.BranchId;
        log.DepartmentId = employee.DepartmentId;
        log.SectionId = employee.SectionId;
        log.EmployeeId = employee.Id;
        log.EmployeeNo = employee.EmployeeNo;
        log.ProcessStatus = "Pending";
        log.ErrorMessage = null;
        log.IsProcessed = false;
        log.LastModificationTime = now;
        log.LastModifierId = _currentUser.UserId;
        log.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);

        var result = await _logs.ProcessIdsAsync([log.Id], cancellationToken);
        var updated = await _db.AttendanceDeviceLogs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == log.Id, cancellationToken);

        var processed = updated?.IsProcessed == true &&
                        string.Equals(updated.ProcessStatus, "Processed", StringComparison.OrdinalIgnoreCase);
        var status = updated?.ProcessStatus ?? log.ProcessStatus;
        var message = processed
            ? $"Punch assigned to {employee.EmployeeNo} and processed into attendance."
            : $"Punch assigned to {employee.EmployeeNo}, but processing {status.ToLowerInvariant()}: {updated?.ErrorMessage ?? result.Message}";

        return new AssignUnmatchedPunchResultDto(
            log.Id,
            employee.Id,
            employee.EmployeeNo,
            status,
            processed,
            mappingSaved,
            message);
    }

    public Task<DeviceLogProcessResultDto> ReprocessAsync(
        DeviceLogProcessRequest request,
        CancellationToken cancellationToken = default) =>
        _logs.ProcessAsync(request, cancellationToken);
}
