using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;

namespace MultiTERP.Application.HRM.Services;

public sealed class DeviceSyncStatusService : IDeviceSyncStatusService
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public DeviceSyncStatusService(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<DeviceSyncOverviewDto> GetOverviewAsync(
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var onlineThreshold = now.AddMinutes(-AttendanceDeviceConnectionDefaults.OnlineThresholdMinutes);

        var devices = await _db.AttendanceDevices
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        var connections = await _db.AttendanceDeviceConnections
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var connectionByDevice = connections
            .GroupBy(x => x.DeviceId)
            .ToDictionary(g => g.Key, g => g.First());

        var logs = await _db.AttendanceDeviceLogs
            .AsNoTracking()
            .Where(x => x.DeviceId.HasValue)
            .Select(x => new
            {
                DeviceId = x.DeviceId!.Value,
                x.PunchTime,
                x.IsProcessed,
                x.ProcessStatus
            })
            .ToListAsync(cancellationToken);
        var logsByDevice = logs
            .GroupBy(x => x.DeviceId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var rows = new List<DeviceSyncStatusRowDto>();
        foreach (var device in devices)
        {
            connectionByDevice.TryGetValue(device.Id, out var connection);
            logsByDevice.TryGetValue(device.Id, out var deviceLogs);
            deviceLogs ??= [];

            var lastPunchAt = deviceLogs.Count > 0
                ? deviceLogs.Max(x => x.PunchTime)
                : (DateTime?)null;
            var lastDataAt = deviceLogs.Count > 0
                ? deviceLogs.Max(x => x.PunchTime)
                : (DateTime?)null;
            var lastSeen = connection?.LastSeenAtUtc ?? lastPunchAt;
            var hasCode = connection is not null &&
                          connection.IsEnabled &&
                          !string.IsNullOrWhiteSpace(connection.ConnectionCodeHash);
            var isOnline = device.IsActive &&
                           hasCode &&
                           connection!.LastSeenAtUtc.HasValue &&
                           connection.LastSeenAtUtc.Value >= onlineThreshold;

            var state = !device.IsActive
                ? "Inactive"
                : !hasCode
                    ? "Not Configured"
                    : isOnline
                        ? "Online"
                        : connection!.LastSeenAtUtc.HasValue || lastPunchAt.HasValue
                            ? "Offline"
                            : "Never Connected";

            rows.Add(new DeviceSyncStatusRowDto(
                device.Id,
                device.Name,
                device.Code,
                device.DeviceType,
                device.Location,
                device.IsActive,
                isOnline,
                state,
                hasCode,
                connection?.ConnectionCodePrefix,
                lastSeen,
                lastDataAt,
                connection?.LastPunchAtUtc ?? lastPunchAt,
                connection?.LastIpAddress,
                deviceLogs.Count,
                deviceLogs.Count(x => !x.IsProcessed && x.ProcessStatus == "Pending"),
                deviceLogs.Count(x => x.ProcessStatus == "Failed"),
                deviceLogs.Count(x => x.ProcessStatus == "Processed"),
                deviceLogs.Count(x => x.ProcessStatus == "Skipped")));
        }

        return new DeviceSyncOverviewDto(
            now,
            AttendanceDeviceConnectionDefaults.OnlineThresholdMinutes,
            rows.Count,
            rows.Count(x => x.IsActive),
            rows.Count(x => x.IsOnline),
            rows.Count(x => x.IsActive && !x.IsOnline),
            rows.Count(x => x.IsActive &&
                           !x.ConnectionState.Equals("Online", StringComparison.OrdinalIgnoreCase) &&
                           !x.LastSeenAtUtc.HasValue &&
                           !x.LastDataReceivedAtUtc.HasValue),
            rows.Sum(x => x.PendingLogs),
            rows.Sum(x => x.FailedLogs),
            rows);
    }
}
