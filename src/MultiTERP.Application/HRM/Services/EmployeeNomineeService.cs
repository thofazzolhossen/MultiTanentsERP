using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class EmployeeNomineeService : IEmployeeNomineeService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeNomineeService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeNomineeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.EmployeeNominees
            .AsNoTracking()
            .Include(x => x.Employee)
            .OrderByDescending(x => x.IsPrimary)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<EmployeeNomineeDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeNominees
            .AsNoTracking()
            .Include(x => x.Employee)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity?.ToDto();
    }

    public Task<EmployeeMovementLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        EmployeeLifecycleLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeNomineeDto> CreateAsync(
        EmployeeNomineeRequest request,
        string? photoPath,
        CancellationToken cancellationToken = default)
    {
        await EnsureEmployeeExistsAsync(request.EmployeeId, cancellationToken);
        await EnsureShareWithinLimitAsync(request, null, cancellationToken);

        if (request.IsPrimary)
        {
            await ClearOtherPrimariesAsync(request.EmployeeId, null, cancellationToken);
        }

        var now = _clock.UtcNow;
        var entity = new EmployeeNominee
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N"),
            PhotoPath = photoPath
        };

        entity.Apply(request);
        _db.EmployeeNominees.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task<string?> UpdateAsync(
        Guid id,
        EmployeeNomineeRequest request,
        string? newPhotoPath,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeNominees.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeNominee), id);

        await EnsureEmployeeExistsAsync(request.EmployeeId, cancellationToken);
        await EnsureShareWithinLimitAsync(request, id, cancellationToken);

        if (request.IsPrimary)
        {
            await ClearOtherPrimariesAsync(request.EmployeeId, id, cancellationToken);
        }

        var previousPhotoPath = entity.PhotoPath;
        entity.Apply(request);

        if (!string.IsNullOrWhiteSpace(newPhotoPath))
        {
            entity.PhotoPath = newPhotoPath;
        }
        else if (request.RemovePhoto)
        {
            entity.PhotoPath = null;
        }

        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
        return previousPhotoPath;
    }

    public async Task<string?> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeNominees.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeNominee), id);

        var photoPath = entity.PhotoPath;
        _db.EmployeeNominees.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return photoPath;
    }

    private async Task EnsureEmployeeExistsAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        if (!await _db.Employees.AnyAsync(e => e.Id == employeeId, cancellationToken))
        {
            throw new ValidationAppException("Select a valid employee.");
        }
    }

    private async Task EnsureShareWithinLimitAsync(
        EmployeeNomineeRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (!request.SharePercentage.HasValue)
        {
            return;
        }

        var existing = await _db.EmployeeNominees
            .Where(x => x.EmployeeId == request.EmployeeId && (excludeId == null || x.Id != excludeId.Value))
            .SumAsync(x => x.SharePercentage ?? 0m, cancellationToken);

        if (existing + request.SharePercentage.Value > 100m)
        {
            throw new ValidationAppException(
                $"Total nominee share for this employee cannot exceed 100%. Remaining share: {Math.Max(0m, 100m - existing):0.##}%.");
        }
    }

    private async Task ClearOtherPrimariesAsync(
        Guid employeeId,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var others = await _db.EmployeeNominees
            .Where(x => x.EmployeeId == employeeId && x.IsPrimary && (excludeId == null || x.Id != excludeId.Value))
            .ToListAsync(cancellationToken);

        foreach (var other in others)
        {
            other.IsPrimary = false;
        }
    }
}
