using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class ShiftScheduleService : IShiftScheduleService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public ShiftScheduleService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ShiftScheduleDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await QuerySchedules()
            .AsNoTracking()
            .OrderByDescending(x => x.EffectiveFrom)
            .ThenBy(x => x.Title)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<ShiftScheduleDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await QuerySchedules()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public Task<AttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        AttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<ShiftScheduleDto> CreateAsync(
        ShiftScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureShiftExistsAsync(request.ShiftId, cancellationToken);

        var now = _clock.UtcNow;
        var entity = new ShiftSchedule
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);

        _db.ShiftSchedules.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        ShiftScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.ShiftSchedules.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(ShiftSchedule), id);

        await EnsureShiftExistsAsync(request.ShiftId, cancellationToken);
        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.ShiftSchedules.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(ShiftSchedule), id);

        _db.ShiftSchedules.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<ShiftSchedule> QuerySchedules() =>
        _db.ShiftSchedules.Include(x => x.Shift);

    private async Task EnsureShiftExistsAsync(Guid shiftId, CancellationToken cancellationToken)
    {
        if (!await _db.Shifts.AnyAsync(x => x.Id == shiftId, cancellationToken))
        {
            throw new ValidationAppException("The selected shift no longer exists.");
        }
    }
}
