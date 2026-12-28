using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

/// <summary>
/// Key-authenticated ingress used by biometric / attendance machines. The
/// device presents its connection code in the X-Device-Code header; punches are
/// stored as raw device logs (deduplicated) and resolved to employees through
/// biometric mappings, then employee numbers. Processing into attendance stays
/// on the standard device log pipeline.
/// </summary>
public sealed class AttendanceDeviceIngressService : IAttendanceDeviceIngressService
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public AttendanceDeviceIngressService(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<AttendanceDevicePunchIngestResultDto> IngestPunchAsync(
        string? deviceCode,
        AttendanceDevicePunchInput? punch,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (punch is null)
        {
            return InvalidResult("A punch payload is required.");
        }

        return await IngestPunchesAsync(
            deviceCode,
            new AttendanceDevicePunchBatchRequest { Punches = [punch] },
            ipAddress,
            cancellationToken);
    }

    public async Task<AttendanceDevicePunchIngestResultDto> IngestPunchesAsync(
        string? deviceCode,
        AttendanceDevicePunchBatchRequest? request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var (connection, device, authResult) = await AuthenticateAsync(deviceCode, cancellationToken);
        if (authResult is not null)
        {
            return authResult;
        }

        if (request?.Punches is null || request.Punches.Count == 0)
        {
            return new AttendanceDevicePunchIngestResultDto(
                AttendanceDeviceIngestStatus.Invalid,
                "At least one punch is required.",
                device!.Id,
                device.Name,
                0, 0, 0, 0, 0, 0,
                ["At least one punch is required."]);
        }

        var now = _clock.UtcNow;
        var tenantId = connection!.TenantId;

        var employees = await _db.Employees
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsDeleted)
            .ToListAsync(cancellationToken);
        var mappings = await _db.EmployeeBiometricMappings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsDeleted)
            .ToListAsync(cancellationToken);
        var employeesById = employees.ToDictionary(x => x.Id);
        var employeesByNo = AttendanceDeviceLogMatching.BuildByEmployeeNo(employees);
        var employeesByBiometric = AttendanceDeviceLogMatching.BuildByBiometricId(mappings, employeesById);

        var validPunchTimes = request.Punches
            .Where(x => x is not null && x.PunchTime != default)
            .Select(x => x.PunchTime)
            .ToList();
        var existingLogs = Array.Empty<AttendanceDeviceLog>();
        if (validPunchTimes.Count > 0)
        {
            var minTime = validPunchTimes.Min();
            var maxTime = validPunchTimes.Max();
            existingLogs = await _db.AttendanceDeviceLogs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x => x.TenantId == tenantId &&
                            x.DeviceId == device!.Id &&
                            !x.IsDeleted &&
                            x.PunchTime >= minTime &&
                            x.PunchTime <= maxTime)
                .ToArrayAsync(cancellationToken);
        }

        var seenKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var existing in existingLogs)
        {
            if (DailyAttendanceMappings.TryCanonicalPunchType(existing.PunchType, out var existingType))
            {
                seenKeys.Add(BuildDedupeKey(
                    existing.PunchTime,
                    existingType,
                    existing.BiometricId,
                    existing.EmployeeNo));
            }
        }

        var errors = new List<string>();
        var acceptedLogs = new List<AttendanceDeviceLog>();
        var duplicates = 0;
        var invalid = 0;
        var matched = 0;
        var unmatched = 0;

        for (var index = 0; index < request.Punches.Count; index++)
        {
            var punch = request.Punches[index];
            if (punch is null)
            {
                invalid++;
                errors.Add($"Punch {index + 1}: payload is empty.");
                continue;
            }

            var biometricId = Truncate(
                AttendanceDeviceLogMatching.Normalize(punch.BiometricId) ??
                AttendanceDeviceLogMatching.Normalize(punch.UserId), 80);
            var employeeNo = Truncate(AttendanceDeviceLogMatching.Normalize(punch.EmployeeNo), 30);

            if (punch.PunchTime == default)
            {
                invalid++;
                errors.Add($"Punch {index + 1}: punch time is required.");
                continue;
            }

            if (biometricId is null && employeeNo is null)
            {
                invalid++;
                errors.Add($"Punch {index + 1}: biometric ID (or userId) or employee number is required.");
                continue;
            }

            if (!DailyAttendanceMappings.TryCanonicalPunchType(punch.PunchType, out var punchType))
            {
                invalid++;
                errors.Add($"Punch {index + 1}: punch type must be CheckIn or CheckOut.");
                continue;
            }

            var key = BuildDedupeKey(punch.PunchTime, punchType, biometricId, employeeNo);
            if (!seenKeys.Add(key))
            {
                duplicates++;
                continue;
            }

            var probe = new AttendanceDeviceLog
            {
                BiometricId = biometricId,
                EmployeeNo = employeeNo
            };
            var employee = AttendanceDeviceLogMatching.Resolve(
                probe, employeesById, employeesByNo, employeesByBiometric);

            if (employee is not null)
            {
                matched++;
            }
            else
            {
                unmatched++;
            }

            var log = new AttendanceDeviceLog
            {
                TenantId = tenantId,
                DeviceId = device!.Id,
                EmployeeId = employee?.Id,
                EmployeeNo = employee?.EmployeeNo ?? employeeNo,
                BiometricId = biometricId,
                PunchTime = punch.PunchTime,
                PunchType = punchType,
                RawData = Truncate(AttendanceDeviceLogMatching.Normalize(punch.RawData), 4000),
                IsProcessed = false,
                ProcessStatus = "Pending",
                Remarks = Truncate(AttendanceDeviceLogMatching.Normalize(punch.Remarks), 1000),
                CreationTime = now,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            log.ApplyOrganizationScope(request);
            log.ApplyOrganizationScope(punch);
            log.BranchId ??= device.BranchId;
            log.DepartmentId ??= device.DepartmentId;
            log.SectionId ??= device.SectionId;

            acceptedLogs.Add(log);
        }

        if (acceptedLogs.Count > 0)
        {
            _db.AttendanceDeviceLogs.AddRange(acceptedLogs);
            connection.LastPunchAtUtc = acceptedLogs.Max(x => x.PunchTime);
        }

        connection.LastSeenAtUtc = now;
        connection.LastIpAddress = Truncate(ipAddress, 64);
        connection.LastModificationTime = now;
        connection.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);

        var message =
            $"Received {request.Punches.Count} punch{(request.Punches.Count == 1 ? string.Empty : "es")}: " +
            $"{acceptedLogs.Count} accepted ({matched} matched, {unmatched} unmatched), " +
            $"{duplicates} duplicate{(duplicates == 1 ? string.Empty : "s")}, " +
            $"{invalid} invalid.";

        return new AttendanceDevicePunchIngestResultDto(
            AttendanceDeviceIngestStatus.Accepted,
            message,
            device!.Id,
            device.Name,
            request.Punches.Count,
            acceptedLogs.Count,
            duplicates,
            invalid,
            matched,
            unmatched,
            errors);
    }

    public async Task<AttendanceDeviceHeartbeatResultDto> HeartbeatAsync(
        string? deviceCode,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var (connection, device, authResult) = await AuthenticateAsync(deviceCode, cancellationToken);
        if (authResult is not null)
        {
            return new AttendanceDeviceHeartbeatResultDto(
                authResult.Status,
                authResult.Message,
                authResult.DeviceId,
                authResult.DeviceName,
                null);
        }

        var now = _clock.UtcNow;
        connection!.LastSeenAtUtc = now;
        connection.LastIpAddress = Truncate(ipAddress, 64);
        connection.LastModificationTime = now;
        connection.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);

        return new AttendanceDeviceHeartbeatResultDto(
            AttendanceDeviceIngestStatus.Accepted,
            $"Heartbeat received for {device!.Name}.",
            device.Id,
            device.Name,
            now);
    }

    private async Task<(AttendanceDeviceConnection? Connection, AttendanceDeviceSetup? Device,
        AttendanceDevicePunchIngestResultDto? Error)> AuthenticateAsync(
        string? deviceCode,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(deviceCode))
        {
            return (null, null, new AttendanceDevicePunchIngestResultDto(
                AttendanceDeviceIngestStatus.Unauthorized,
                $"Missing {AttendanceDeviceConnectionDefaults.HeaderName} header.",
                null, null, 0, 0, 0, 0, 0, 0, []));
        }

        var trimmed = deviceCode.Trim();
        var hash = AttendanceDeviceCode.Hash(trimmed);
        var connection = await _db.AttendanceDeviceConnections
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => !x.IsDeleted && x.ConnectionCodeHash == hash, cancellationToken);

        if (connection is null || !AttendanceDeviceCode.Matches(trimmed, connection.ConnectionCodeHash))
        {
            return (null, null, new AttendanceDevicePunchIngestResultDto(
                AttendanceDeviceIngestStatus.Unauthorized,
                "Invalid device connection code.",
                null, null, 0, 0, 0, 0, 0, 0, []));
        }

        if (!connection.IsEnabled)
        {
            return (connection, null, new AttendanceDevicePunchIngestResultDto(
                AttendanceDeviceIngestStatus.Disabled,
                "This device connection code has been revoked. Generate a new code from the Device Connection Codes page.",
                connection.DeviceId, null, 0, 0, 0, 0, 0, 0, []));
        }

        var device = await _db.AttendanceDevices
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == connection.DeviceId &&
                     x.TenantId == connection.TenantId &&
                     !x.IsDeleted,
                cancellationToken);

        if (device is null)
        {
            return (connection, null, new AttendanceDevicePunchIngestResultDto(
                AttendanceDeviceIngestStatus.Failed,
                "The device configured for this connection code no longer exists.",
                connection.DeviceId, null, 0, 0, 0, 0, 0, 0, []));
        }

        if (!device.IsActive)
        {
            return (connection, device, new AttendanceDevicePunchIngestResultDto(
                AttendanceDeviceIngestStatus.Disabled,
                $"Attendance device '{device.Name}' is inactive. Enable it on the Attendance Device Setup page.",
                device.Id, device.Name, 0, 0, 0, 0, 0, 0, []));
        }

        return (connection, device, null);
    }

    private static string BuildDedupeKey(
        DateTime punchTime,
        string punchType,
        string? biometricId,
        string? employeeNo)
    {
        var identity = !string.IsNullOrWhiteSpace(biometricId)
            ? "B:" + biometricId.Trim().ToLowerInvariant()
            : "E:" + (employeeNo ?? string.Empty).Trim().ToLowerInvariant();

        return $"{punchTime.Ticks}|{punchType.ToLowerInvariant()}|{identity}";
    }

    private static string? Truncate(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= max ? trimmed : trimmed[..max];
    }

    private static AttendanceDevicePunchIngestResultDto InvalidResult(string message) =>
        new(
            AttendanceDeviceIngestStatus.Invalid,
            message,
            null, null, 0, 0, 0, 0, 0, 0,
            [message]);
}
