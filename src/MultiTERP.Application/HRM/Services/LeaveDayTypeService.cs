using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveDayTypeService : ILeaveDayTypeService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveDayTypeService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveDayTypeDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await OrganizationScopeFilter
            .Apply(_db.LeaveDayTypes.AsNoTracking(), branchIds, departmentIds, sectionIds, employeeIds)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<LeaveDayTypeDto> CreateAsync(
        LeaveDayTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureValidAsync(request, null, cancellationToken);

        var entity = new LeaveDayType
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);
        _db.LeaveDayTypes.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LeaveDayTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveDayTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveDayType), id);

        await EnsureValidAsync(request, id, cancellationToken);

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveDayTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveDayType), id);

        _db.LeaveDayTypes.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureValidAsync(
        LeaveDayTypeRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (request.IsHalfDay && request.DayValue > 0.5m)
        {
            throw new ValidationAppException("A half-day leave type cannot be more than 0.5 day.");
        }

        if (!request.IsHalfDay && request.DayValue <= 0.5m)
        {
            throw new ValidationAppException("A full-day leave type must be more than 0.5 day.");
        }

        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        if (await _db.LeaveDayTypes.AnyAsync(
                x => (excludeId == null || x.Id != excludeId.Value) && (x.Code == code || x.Name == name),
                cancellationToken))
        {
            throw new ValidationAppException("A leave day type with this name or code already exists.");
        }
    }
}
