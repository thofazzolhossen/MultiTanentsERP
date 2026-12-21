using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class BranchService : IBranchService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public BranchService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<BranchDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.Branches
            .AsNoTracking()
            .OrderByDescending(x => x.IsHeadOffice)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<BranchDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await _db.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return row?.ToDto();
    }

    public async Task<BranchDto> CreateAsync(
        BranchRequest request,
        CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.Branches.AnyAsync(x => x.Code == code, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Branch code '{code}' already exists.");
        }

        if (request.IsHeadOffice)
        {
            await ClearHeadOfficeAsync(null, cancellationToken);
        }

        var entity = new Branch
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        entity.Apply(request);

        _db.Branches.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        BranchRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.Branches.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Branch), id);

        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.Branches
            .AnyAsync(x => x.Code == code && x.Id != id, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Branch code '{code}' already exists.");
        }

        if (request.IsHeadOffice)
        {
            await ClearHeadOfficeAsync(id, cancellationToken);
        }

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.Branches.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Branch), id);

        _db.Branches.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ClearHeadOfficeAsync(Guid? exceptId, CancellationToken cancellationToken)
    {
        var currentHeadOffices = await _db.Branches
            .Where(x => x.IsHeadOffice && (!exceptId.HasValue || x.Id != exceptId.Value))
            .ToListAsync(cancellationToken);

        foreach (var branch in currentHeadOffices)
        {
            branch.IsHeadOffice = false;
        }
    }
}
