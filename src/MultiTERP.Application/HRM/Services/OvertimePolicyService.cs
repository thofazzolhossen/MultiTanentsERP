using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class OvertimePolicyService : IOvertimePolicyService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public OvertimePolicyService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<OvertimePolicyDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.OvertimePolicies
            .AsNoTracking()
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<OvertimePolicyDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await _db.OvertimePolicies
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public async Task<OvertimePolicyDto> CreateAsync(
        OvertimePolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.OvertimePolicies.AnyAsync(x => x.Code == code, cancellationToken))
        {
            throw new ValidationAppException($"Overtime policy code '{code}' already exists.");
        }

        if (request.IsDefault)
        {
            await ClearOtherDefaultsAsync(null, cancellationToken);
        }

        var now = _clock.UtcNow;
        var entity = new OvertimePolicy
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);

        _db.OvertimePolicies.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        OvertimePolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.OvertimePolicies.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(OvertimePolicy), id);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.OvertimePolicies.AnyAsync(x => x.Code == code && x.Id != id, cancellationToken))
        {
            throw new ValidationAppException($"Overtime policy code '{code}' already exists.");
        }

        if (request.IsDefault)
        {
            await ClearOtherDefaultsAsync(id, cancellationToken);
        }

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.OvertimePolicies.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(OvertimePolicy), id);

        _db.OvertimePolicies.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ClearOtherDefaultsAsync(Guid? excludeId, CancellationToken cancellationToken)
    {
        var others = await _db.OvertimePolicies
            .Where(x => x.IsDefault && (excludeId == null || x.Id != excludeId.Value))
            .ToListAsync(cancellationToken);

        foreach (var other in others)
        {
            other.IsDefault = false;
        }
    }
}
