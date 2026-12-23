using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class ShiftRotationService : IShiftRotationService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public ShiftRotationService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ShiftRotationDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await QueryRotations()
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<ShiftRotationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await QueryRotations()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public Task<AttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        AttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<ShiftRotationDto> CreateAsync(
        ShiftRotationRequest request,
        CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.ShiftRotations.AnyAsync(x => x.Code == code, cancellationToken))
        {
            throw new ValidationAppException($"Shift rotation code '{code}' already exists.");
        }

        await EnsureItemsAsync(request, cancellationToken);
        await EnsureNoDuplicateShiftsAsync(request, cancellationToken);

        var now = _clock.UtcNow;
        var tenantId = _currentUser.TenantId ?? Guid.Empty;
        var entity = new ShiftRotation
        {
            TenantId = tenantId,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);

        foreach (var item in request.Items.OrderBy(i => i.Sequence))
        {
            entity.Items.Add(new ShiftRotationItem
            {
                TenantId = tenantId,
                ShiftRotationId = entity.Id,
                ShiftId = item.ShiftId,
                Sequence = item.Sequence,
                Days = item.Days,
                CreationTime = now,
                CreatorId = _currentUser.UserId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            });
        }

        _db.ShiftRotations.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        ShiftRotationRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.ShiftRotations
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(ShiftRotation), id);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.ShiftRotations.AnyAsync(x => x.Code == code && x.Id != id, cancellationToken))
        {
            throw new ValidationAppException($"Shift rotation code '{code}' already exists.");
        }

        await EnsureItemsAsync(request, cancellationToken);
        await EnsureNoDuplicateShiftsAsync(request, cancellationToken);

        var now = _clock.UtcNow;
        var tenantId = _currentUser.TenantId ?? Guid.Empty;

        entity.Apply(request);
        entity.LastModificationTime = now;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        var existingItems = entity.Items.ToList();
        entity.Items.Clear();
        _db.ShiftRotationItems.RemoveRange(existingItems);
        foreach (var item in request.Items.OrderBy(i => i.Sequence))
        {
            _db.ShiftRotationItems.Add(new ShiftRotationItem
            {
                TenantId = tenantId,
                ShiftRotationId = entity.Id,
                ShiftId = item.ShiftId,
                Sequence = item.Sequence,
                Days = item.Days,
                CreationTime = now,
                CreatorId = _currentUser.UserId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.ShiftRotations
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(ShiftRotation), id);

        _db.ShiftRotations.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<ShiftRotation> QueryRotations() =>
        _db.ShiftRotations
            .Include(x => x.Items)
            .ThenInclude(x => x.Shift);

    private async Task EnsureItemsAsync(ShiftRotationRequest request, CancellationToken cancellationToken)
    {
        if (request.Items.Count == 0)
        {
            throw new ValidationAppException("Add at least one shift to the rotation.");
        }

        if (request.Items.Any(i => i.Sequence <= 0 || i.Days <= 0))
        {
            throw new ValidationAppException("Sequence and days must be greater than zero.");
        }

        var shiftIds = request.Items.Select(i => i.ShiftId).Distinct().ToList();
        var existingIds = await _db.Shifts
            .AsNoTracking()
            .Where(x => shiftIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (existingIds.Count != shiftIds.Count)
        {
            throw new ValidationAppException("One or more selected shifts no longer exist.");
        }
    }

    private async Task EnsureNoDuplicateShiftsAsync(ShiftRotationRequest request, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        if (request.Items.Select(i => i.ShiftId).Distinct().Count() != request.Items.Count)
        {
            throw new ValidationAppException("Each shift can appear only once in a rotation.");
        }
    }
}
