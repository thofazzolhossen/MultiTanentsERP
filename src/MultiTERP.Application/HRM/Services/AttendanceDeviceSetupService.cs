using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class AttendanceDeviceSetupService : IAttendanceDeviceSetupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public AttendanceDeviceSetupService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<AttendanceDeviceSetupDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.AttendanceDevices
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<AttendanceDeviceSetupDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await _db.AttendanceDevices
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public async Task<AttendanceDeviceSetupDto> CreateAsync(
        AttendanceDeviceSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureUniqueAsync(request, null, cancellationToken);

        var now = _clock.UtcNow;
        var entity = new AttendanceDeviceSetup
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);

        _db.AttendanceDevices.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        AttendanceDeviceSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceDevices.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceDeviceSetup), id);

        await EnsureUniqueAsync(request, id, cancellationToken);
        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceDevices.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceDeviceSetup), id);

        _db.AttendanceDevices.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureUniqueAsync(
        AttendanceDeviceSetupRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.AttendanceDevices.AnyAsync(
                x => x.Code == code && (excludeId == null || x.Id != excludeId.Value),
                cancellationToken))
        {
            throw new ValidationAppException($"Attendance device code '{code}' already exists.");
        }

        var serial = request.SerialNumber.Trim();
        if (await _db.AttendanceDevices.AnyAsync(
                x => x.SerialNumber == serial && (excludeId == null || x.Id != excludeId.Value),
                cancellationToken))
        {
            throw new ValidationAppException($"Attendance device serial number '{serial}' already exists.");
        }
    }
}
