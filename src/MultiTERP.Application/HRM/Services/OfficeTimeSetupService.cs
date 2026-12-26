using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class OfficeTimeSetupService : IOfficeTimeSetupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public OfficeTimeSetupService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<OfficeTimeSetupDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.OfficeTimeSetups
            .AsNoTracking()
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<OfficeTimeSetupDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await _db.OfficeTimeSetups
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public async Task<OfficeTimeSetupDto> CreateAsync(
        OfficeTimeSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.OfficeTimeSetups.AnyAsync(x => x.Code == code, cancellationToken))
        {
            throw new ValidationAppException($"Office time setup code '{code}' already exists.");
        }

        var now = _clock.UtcNow;
        var entity = new OfficeTimeSetup
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);

        if (entity.IsDefault)
        {
            await ClearOtherDefaultsAsync(entity, cancellationToken);
        }

        _db.OfficeTimeSetups.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        OfficeTimeSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.OfficeTimeSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(OfficeTimeSetup), id);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.OfficeTimeSetups.AnyAsync(x => x.Code == code && x.Id != id, cancellationToken))
        {
            throw new ValidationAppException($"Office time setup code '{code}' already exists.");
        }

        entity.Apply(request);
        if (entity.IsDefault)
        {
            await ClearOtherDefaultsAsync(entity, cancellationToken);
        }

        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.OfficeTimeSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(OfficeTimeSetup), id);

        _db.OfficeTimeSetups.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ClearOtherDefaultsAsync(
        OfficeTimeSetup current,
        CancellationToken cancellationToken)
    {
        var otherDefaults = await _db.OfficeTimeSetups
            .Where(x => x.IsDefault && x.Id != current.Id)
            .ToListAsync(cancellationToken);

        foreach (var other in otherDefaults)
        {
            other.IsDefault = false;
            other.LastModificationTime = _clock.UtcNow;
            other.LastModifierId = _currentUser.UserId;
            other.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }
    }
}
