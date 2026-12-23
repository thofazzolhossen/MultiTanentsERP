using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LateEarlyOutPolicyService : ILateEarlyOutPolicyService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LateEarlyOutPolicyService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LateEarlyOutPolicyDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.LateEarlyOutPolicies
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<LateEarlyOutPolicyDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await _db.LateEarlyOutPolicies
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public async Task<LateEarlyOutPolicyDto> CreateAsync(
        LateEarlyOutPolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.LateEarlyOutPolicies.AnyAsync(x => x.Code == code, cancellationToken))
        {
            throw new ValidationAppException($"Late & early out policy code '{code}' already exists.");
        }

        var now = _clock.UtcNow;
        var entity = new LateEarlyOutPolicy
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);

        _db.LateEarlyOutPolicies.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LateEarlyOutPolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LateEarlyOutPolicies.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LateEarlyOutPolicy), id);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.LateEarlyOutPolicies.AnyAsync(x => x.Code == code && x.Id != id, cancellationToken))
        {
            throw new ValidationAppException($"Late & early out policy code '{code}' already exists.");
        }

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LateEarlyOutPolicies.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LateEarlyOutPolicy), id);

        _db.LateEarlyOutPolicies.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
