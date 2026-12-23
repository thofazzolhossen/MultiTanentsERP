using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class AttendanceLocationSetupService : IAttendanceLocationSetupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public AttendanceLocationSetupService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<AttendanceLocationSetupDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.AttendanceLocations
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<AttendanceLocationSetupDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await _db.AttendanceLocations
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public async Task<AttendanceLocationSetupDto> CreateAsync(
        AttendanceLocationSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.AttendanceLocations.AnyAsync(x => x.Code == code, cancellationToken))
        {
            throw new ValidationAppException($"Attendance location code '{code}' already exists.");
        }

        var now = _clock.UtcNow;
        var entity = new AttendanceLocationSetup
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);

        _db.AttendanceLocations.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        AttendanceLocationSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceLocations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceLocationSetup), id);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.AttendanceLocations.AnyAsync(x => x.Code == code && x.Id != id, cancellationToken))
        {
            throw new ValidationAppException($"Attendance location code '{code}' already exists.");
        }

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceLocations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceLocationSetup), id);

        _db.AttendanceLocations.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
