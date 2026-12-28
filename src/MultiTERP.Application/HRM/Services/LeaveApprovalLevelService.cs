using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveApprovalLevelService : ILeaveApprovalLevelService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveApprovalLevelService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveApprovalLevelDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await OrganizationScopeFilter
            .Apply(BaseQuery(), branchIds, departmentIds, sectionIds, employeeIds)
            .OrderBy(x => x.LeavePolicyId)
            .ThenBy(x => x.LevelNumber)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);

    public async Task<LeaveApprovalLevelDto> CreateAsync(
        LeaveApprovalLevelRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureValidAsync(request, null, cancellationToken);

        var entity = new LeaveApprovalLevel
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);
        _db.LeaveApprovalLevels.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LeaveApprovalLevelRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveApprovalLevels.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveApprovalLevel), id);

        await EnsureValidAsync(request, id, cancellationToken);

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveApprovalLevels.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveApprovalLevel), id);
        _db.LeaveApprovalLevels.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureValidAsync(
        LeaveApprovalLevelRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (!await _db.LeavePolicies.AnyAsync(x => x.Id == request.LeavePolicyId, cancellationToken))
        {
            throw new ValidationAppException("The selected leave policy no longer exists.");
        }

        if (await _db.LeaveApprovalLevels.AnyAsync(
                x => (excludeId == null || x.Id != excludeId.Value) &&
                     x.LeavePolicyId == request.LeavePolicyId &&
                     x.LevelNumber == request.LevelNumber,
                cancellationToken))
        {
            throw new ValidationAppException(
                $"Level {request.LevelNumber} is already configured for this leave policy.");
        }
    }

    private IQueryable<LeaveApprovalLevel> BaseQuery() =>
        _db.LeaveApprovalLevels
            .AsNoTracking()
            .Include(x => x.LeavePolicy)
            .ThenInclude(x => x!.LeaveType);

    private Task<LeaveApprovalLevel> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        BaseQuery().FirstAsync(x => x.Id == id, cancellationToken);
}
