using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveTypeService : ILeaveTypeService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveTypeService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveTypeDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await OrganizationScopeFilter
            .Apply(_db.LeaveTypes.AsNoTracking(), branchIds, departmentIds, sectionIds, employeeIds)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<LeaveTypeDto> CreateAsync(
        LeaveTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.LeaveTypes.AnyAsync(x => x.Code == code || x.Name == request.Name.Trim(), cancellationToken))
        {
            throw new ValidationAppException("A leave type with this name or code already exists.");
        }

        var now = _clock.UtcNow;
        var entity = new LeaveType
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);
        _db.LeaveTypes.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LeaveTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveType), id);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.LeaveTypes.AnyAsync(
                x => x.Id != id && (x.Code == code || x.Name == request.Name.Trim()),
                cancellationToken))
        {
            throw new ValidationAppException("A leave type with this name or code already exists.");
        }

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveType), id);

        var inUse = await _db.LeavePolicies.AnyAsync(x => x.LeaveTypeId == id, cancellationToken) ||
                    await _db.LeaveEntitlements.AnyAsync(x => x.LeaveTypeId == id, cancellationToken) ||
                    await _db.LeaveOpeningBalances.AnyAsync(x => x.LeaveTypeId == id, cancellationToken) ||
                    await _db.LeaveApplications.AnyAsync(x => x.LeaveTypeId == id, cancellationToken) ||
                    await _db.LeaveAdjustments.AnyAsync(x => x.LeaveTypeId == id, cancellationToken) ||
                    await _db.LeaveCarryForwardRules.AnyAsync(x => x.LeaveTypeId == id, cancellationToken) ||
                    await _db.LeaveEncashmentRules.AnyAsync(x => x.LeaveTypeId == id, cancellationToken);

        if (inUse)
        {
            throw new ValidationAppException("This leave type is referenced by policies, rules, balances or applications and cannot be deleted.");
        }

        _db.LeaveTypes.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
