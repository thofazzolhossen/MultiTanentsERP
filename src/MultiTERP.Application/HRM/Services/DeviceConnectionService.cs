using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class DeviceConnectionService : IDeviceConnectionService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public DeviceConnectionService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<DeviceConnectionCodeDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var devices = await _db.AttendanceDevices
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        var connections = await _db.AttendanceDeviceConnections
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var byDevice = connections
            .GroupBy(x => x.DeviceId)
            .ToDictionary(g => g.Key, g => g.First());

        return devices.Select(device =>
        {
            byDevice.TryGetValue(device.Id, out var connection);
            var hasCode = connection is not null &&
                connection.IsEnabled &&
                !string.IsNullOrWhiteSpace(connection.ConnectionCodeHash);
            return new DeviceConnectionCodeDto(
                device.Id,
                device.Name,
                device.Code,
                device.DeviceType,
                device.Location,
                device.IsActive,
                hasCode,
                hasCode && !string.IsNullOrWhiteSpace(connection!.ConnectionCodePrefix)
                    ? connection.ConnectionCodePrefix
                    : null,
                connection?.CreationTime,
                connection?.LastSeenAtUtc,
                connection?.LastPunchAtUtc);
        }).ToList();
    }

    public async Task<DeviceConnectionCodeIssuedDto> GenerateCodeAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default)
    {
        var device = await _db.AttendanceDevices
            .FirstOrDefaultAsync(x => x.Id == deviceId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceDeviceSetup), deviceId);

        var now = _clock.UtcNow;
        var code = AttendanceDeviceCode.Create();
        var prefix = AttendanceDeviceCode.ShortPrefix(code);
        var hash = AttendanceDeviceCode.Hash(code);

        var connection = await _db.AttendanceDeviceConnections
            .FirstOrDefaultAsync(x => x.DeviceId == deviceId, cancellationToken);

        if (connection is null)
        {
            connection = new AttendanceDeviceConnection
            {
                TenantId = _currentUser.TenantId ?? Guid.Empty,
                DeviceId = device.Id,
                CreationTime = now,
                CreatorId = _currentUser.UserId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            _db.AttendanceDeviceConnections.Add(connection);
        }
        else
        {
            connection.LastModificationTime = now;
            connection.LastModifierId = _currentUser.UserId;
            connection.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }

        connection.ConnectionCodeHash = hash;
        connection.ConnectionCodePrefix = prefix;
        connection.IsEnabled = true;

        await _db.SaveChangesAsync(cancellationToken);

        return new DeviceConnectionCodeIssuedDto(
            device.Id,
            device.Name,
            device.Code,
            code,
            prefix,
            AttendanceDeviceConnectionDefaults.PunchEndpoint,
            AttendanceDeviceConnectionDefaults.HeartbeatEndpoint,
            AttendanceDeviceConnectionDefaults.HeaderName,
            "Connection code generated. Copy it now - it is only shown once.");
    }

    public async Task RevokeCodeAsync(Guid deviceId, CancellationToken cancellationToken = default)
    {
        var connection = await _db.AttendanceDeviceConnections
            .FirstOrDefaultAsync(x => x.DeviceId == deviceId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceDeviceConnection), deviceId);

        connection.ConnectionCodeHash = string.Empty;
        connection.ConnectionCodePrefix = string.Empty;
        connection.IsEnabled = false;
        connection.LastModificationTime = _clock.UtcNow;
        connection.LastModifierId = _currentUser.UserId;
        connection.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }
}
