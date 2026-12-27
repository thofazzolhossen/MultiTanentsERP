using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;

namespace MultiTERP.Application.HRM.Services;

public sealed class AttendanceDeviceLogService : IAttendanceDeviceLogService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public AttendanceDeviceLogService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<AttendanceDeviceLogDto>> GetAllAsync(
        Guid? deviceId,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _db.AttendanceDeviceLogs
            .AsNoTracking()
            .Include(x => x.Device)
            .Include(x => x.Employee)
            .AsQueryable();

        if (deviceId.HasValue && deviceId.Value != Guid.Empty)
        {
            query = query.Where(x => x.DeviceId == deviceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            !string.Equals(status.Trim(), "All", StringComparison.OrdinalIgnoreCase))
        {
            var canonical = status.Trim();
            query = query.Where(x => x.ProcessStatus == canonical);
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

        var rows = await query
            .OrderByDescending(x => x.PunchTime)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<AttendanceDeviceLogDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceDeviceLogs
            .AsNoTracking()
            .Include(x => x.Device)
            .Include(x => x.Employee)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity?.ToDto();
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<AttendanceDeviceLogDto> CreateAsync(
        AttendanceDeviceLogRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.PunchTime == default)
        {
            throw new ValidationAppException("Enter the punch time.");
        }

        if (request.DeviceId.HasValue &&
            !await _db.AttendanceDevices.AnyAsync(x => x.Id == request.DeviceId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected device no longer exists.");
        }

        if (request.EmployeeId.HasValue &&
            !await _db.Employees.AnyAsync(x => x.Id == request.EmployeeId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected employee no longer exists.");
        }

        var punchType = DailyAttendanceMappings.TryCanonicalPunchType(request.PunchType, out var canonicalPunch)
            ? canonicalPunch
            : "CheckIn";

        var now = _clock.UtcNow;
        var entity = new Domain.HRM.Entities.AttendanceDeviceLog
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            DeviceId = request.DeviceId,
            EmployeeId = request.EmployeeId,
            EmployeeNo = string.IsNullOrWhiteSpace(request.EmployeeNo) ? null : request.EmployeeNo.Trim(),
            BiometricId = string.IsNullOrWhiteSpace(request.BiometricId) ? null : request.BiometricId.Trim(),
            PunchTime = request.PunchTime,
            PunchType = punchType,
            RawData = string.IsNullOrWhiteSpace(request.RawData) ? null : request.RawData.Trim(),
            IsProcessed = false,
            ProcessStatus = "Pending",
            Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim(),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        _db.AttendanceDeviceLogs.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task<DeviceLogProcessResultDto> ProcessAsync(
        DeviceLogProcessRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = _db.AttendanceDeviceLogs
            .Where(x => !x.IsProcessed &&
                        (x.ProcessStatus == "Pending" || x.ProcessStatus == "Failed"));

        if (request.DeviceId.HasValue && request.DeviceId.Value != Guid.Empty)
        {
            query = query.Where(x => x.DeviceId == request.DeviceId.Value);
        }

        if (request.FromDate.HasValue)
        {
            var from = request.FromDate.Value.Date;
            query = query.Where(x => x.PunchTime >= from);
        }

        if (request.ToDate.HasValue)
        {
            var to = request.ToDate.Value.Date.AddDays(1);
            query = query.Where(x => x.PunchTime < to);
        }

        var logs = await query
            .OrderBy(x => x.PunchTime)
            .ToListAsync(cancellationToken);

        return await ProcessLogsAsync(logs, cancellationToken);
    }

    public async Task<DeviceLogProcessResultDto> ProcessIdsAsync(
        IReadOnlyCollection<Guid> logIds,
        CancellationToken cancellationToken = default)
    {
        if (logIds is null || logIds.Count == 0)
        {
            return new DeviceLogProcessResultDto(0, 0, 0, 0, "No pending device logs were found.");
        }

        var ids = logIds.Distinct().ToList();
        var logs = await _db.AttendanceDeviceLogs
            .Where(x => ids.Contains(x.Id) &&
                        !x.IsProcessed &&
                        (x.ProcessStatus == "Pending" || x.ProcessStatus == "Failed"))
            .OrderBy(x => x.PunchTime)
            .ToListAsync(cancellationToken);

        return await ProcessLogsAsync(logs, cancellationToken);
    }

    private async Task<DeviceLogProcessResultDto> ProcessLogsAsync(
        List<Domain.HRM.Entities.AttendanceDeviceLog> logs,
        CancellationToken cancellationToken)
    {
        if (logs.Count == 0)
        {
            return new DeviceLogProcessResultDto(0, 0, 0, 0, "No pending device logs were found.");
        }

        var employees = await _db.Employees
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var mappings = await _db.EmployeeBiometricMappings
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var employeesById = employees.ToDictionary(e => e.Id);
        var employeesByNo = AttendanceDeviceLogMatching.BuildByEmployeeNo(employees);
        var employeesByBiometric = AttendanceDeviceLogMatching.BuildByBiometricId(mappings, employeesById);

        var now = _clock.UtcNow;
        var tenantId = _currentUser.TenantId ?? Guid.Empty;
        var actorId = _currentUser.UserId;
        var processed = 0;
        var failed = 0;
        var skipped = 0;
        var addedPunches = new HashSet<(Guid EmployeeId, DateTime PunchTime, string PunchType)>();
        var affected = new Dictionary<(Guid EmployeeId, DateTime Date), (Domain.HRM.Entities.Employee Employee, DateTime Date)>();

        foreach (var log in logs)
        {
            var employee = AttendanceDeviceLogMatching.Resolve(
                log, employeesById, employeesByNo, employeesByBiometric);

            if (employee is null)
            {
                log.IsProcessed = false;
                log.ProcessStatus = "Failed";
                log.ErrorMessage = "Employee could not be matched. Assign an employee or map the biometric ID, then retry.";
                log.ProcessedAt = now;
                log.LastModificationTime = now;
                log.LastModifierId = actorId;
                log.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                failed++;
                continue;
            }

            if (!DailyAttendanceMappings.TryCanonicalPunchType(log.PunchType, out var punchType))
            {
                log.IsProcessed = false;
                log.ProcessStatus = "Failed";
                log.ErrorMessage = "Punch type must be CheckIn or CheckOut.";
                log.ProcessedAt = now;
                log.LastModificationTime = now;
                log.LastModifierId = actorId;
                log.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                failed++;
                continue;
            }

            var key = (employee.Id, log.PunchTime, punchType);
            var duplicate = addedPunches.Contains(key) || await _db.AttendancePunches.AnyAsync(
                x => x.EmployeeId == employee.Id &&
                     x.PunchTime == log.PunchTime &&
                     x.PunchType == punchType,
                cancellationToken);

            if (duplicate)
            {
                log.IsProcessed = true;
                log.ProcessStatus = "Skipped";
                log.ErrorMessage = "A matching punch already exists.";
                log.ProcessedAt = now;
                log.LastModificationTime = now;
                log.LastModifierId = actorId;
                log.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                skipped++;
                continue;
            }

            addedPunches.Add(key);

            _db.AttendancePunches.Add(new Domain.HRM.Entities.AttendancePunch
            {
                TenantId = tenantId,
                EmployeeId = employee.Id,
                BranchId = employee.BranchId,
                DepartmentId = employee.DepartmentId,
                SectionId = employee.SectionId,
                PunchTime = log.PunchTime,
                PunchType = punchType,
                Source = AttendanceSourceValues.DeviceLog,
                DeviceId = log.DeviceId,
                Remarks = "Processed from device log.",
                CreationTime = now,
                CreatorId = actorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            });

            log.EmployeeId = employee.Id;
            log.EmployeeNo = employee.EmployeeNo;
            log.IsProcessed = true;
            log.ProcessStatus = "Processed";
            log.ProcessedAt = now;
            log.ErrorMessage = null;
            log.LastModificationTime = now;
            log.LastModifierId = actorId;
            log.ConcurrencyStamp = Guid.NewGuid().ToString("N");
            processed++;

            affected[(employee.Id, log.PunchTime.Date)] = (employee, log.PunchTime.Date);
        }

        await _db.SaveChangesAsync(cancellationToken);

        if (affected.Count > 0)
        {
            var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
            foreach (var item in affected.Values)
            {
                await AttendanceRecordSync.SyncFromPunchesAsync(
                    _db,
                    tenantId,
                    actorId,
                    now,
                    item.Employee,
                    item.Date,
                    catalog,
                    overwriteExisting: true,
                    AttendanceSourceValues.DeviceLog,
                    cancellationToken);
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        var message =
            $"Processed {processed} device log{(processed == 1 ? string.Empty : "s")}" +
            (failed > 0 ? $", {failed} failed" : string.Empty) +
            (skipped > 0 ? $", {skipped} skipped" : string.Empty) +
            ".";

        return new DeviceLogProcessResultDto(logs.Count, processed, failed, skipped, message);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceDeviceLogs
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.HRM.Entities.AttendanceDeviceLog), id);

        _db.AttendanceDeviceLogs.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
