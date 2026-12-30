using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveYearSettingService : ILeaveYearSettingService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveYearSettingService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveYearSettingDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await OrganizationScopeFilter
            .Apply(_db.LeaveYearSettings.AsNoTracking(), branchIds, departmentIds, sectionIds, employeeIds)
            .OrderByDescending(x => x.Year)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<LeaveYearSettingDto> CreateAsync(
        LeaveYearSettingRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureValidAsync(request, null, cancellationToken);

        if (request.IsCurrent)
        {
            await ClearCurrentAsync(null, cancellationToken);
        }

        var entity = new LeaveYearSetting
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);
        _db.LeaveYearSettings.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        // Link any legacy opening balances that were saved for this year before the
        // leave year was configured in Leave Year Selection.
        var unlinkedBalances = await _db.LeaveOpeningBalances
            .Where(x => x.LeaveYear == entity.Year && x.LeaveYearSettingId == null)
            .ToListAsync(cancellationToken);
        if (unlinkedBalances.Count > 0)
        {
            foreach (var balance in unlinkedBalances)
            {
                balance.LeaveYearSettingId = entity.Id;
            }
            await _db.SaveChangesAsync(cancellationToken);
        }

        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LeaveYearSettingRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveYearSettings.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveYearSetting), id);

        await EnsureValidAsync(request, id, cancellationToken);

        if (entity.Year != request.Year &&
            await HasOpeningBalancesAsync(entity, cancellationToken))
        {
            throw new ValidationAppException(
                "The leave year cannot be changed because employee opening balances exist for this leave year.");
        }

        if (request.IsCurrent)
        {
            await ClearCurrentAsync(id, cancellationToken);
        }

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveYearSettings.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveYearSetting), id);

        if (await HasOpeningBalancesAsync(entity, cancellationToken))
        {
            throw new ValidationAppException(
                $"Cannot delete leave year {entity.Year} because employee opening balances exist for it.");
        }

        _db.LeaveYearSettings.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private Task<bool> HasOpeningBalancesAsync(
        LeaveYearSetting entity,
        CancellationToken cancellationToken) =>
        _db.LeaveOpeningBalances.AnyAsync(
            x => x.LeaveYearSettingId == entity.Id ||
                 (x.LeaveYearSettingId == null &&
                  x.TenantId == entity.TenantId &&
                  x.LeaveYear == entity.Year),
            cancellationToken);

    private async Task EnsureValidAsync(
        LeaveYearSettingRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (request.EndDate.Date < request.StartDate.Date)
        {
            throw new ValidationAppException("The leave year end date cannot be before the start date.");
        }

        if (await _db.LeaveYearSettings.AnyAsync(
                x => (excludeId == null || x.Id != excludeId.Value) && x.Year == request.Year,
                cancellationToken))
        {
            throw new ValidationAppException($"A leave year configuration already exists for {request.Year}.");
        }
    }

    private async Task ClearCurrentAsync(Guid? excludeId, CancellationToken cancellationToken)
    {
        var others = await _db.LeaveYearSettings
            .Where(x => x.IsCurrent && (excludeId == null || x.Id != excludeId.Value))
            .ToListAsync(cancellationToken);

        foreach (var other in others)
        {
            other.IsCurrent = false;
        }
    }
}
