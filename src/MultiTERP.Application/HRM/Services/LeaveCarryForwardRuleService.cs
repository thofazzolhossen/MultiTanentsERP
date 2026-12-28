using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveCarryForwardRuleService : ILeaveCarryForwardRuleService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveCarryForwardRuleService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveCarryForwardRuleDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await OrganizationScopeFilter
            .Apply(_db.LeaveCarryForwardRules.AsNoTracking().Include(x => x.LeaveType), branchIds, departmentIds, sectionIds, employeeIds)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);

    public async Task<LeaveCarryForwardRuleDto> CreateAsync(
        LeaveCarryForwardRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureValidAsync(request, null, cancellationToken);

        var entity = new LeaveCarryForwardRule
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);
        _db.LeaveCarryForwardRules.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LeaveCarryForwardRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveCarryForwardRules.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveCarryForwardRule), id);

        await EnsureValidAsync(request, id, cancellationToken);

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveCarryForwardRules.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveCarryForwardRule), id);

        _db.LeaveCarryForwardRules.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureValidAsync(
        LeaveCarryForwardRuleRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (!await _db.LeaveTypes.AnyAsync(x => x.Id == request.LeaveTypeId, cancellationToken))
        {
            throw new ValidationAppException("The selected leave type no longer exists.");
        }

        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        if (await _db.LeaveCarryForwardRules.AnyAsync(
                x => (excludeId == null || x.Id != excludeId.Value) && (x.Code == code || x.Name == name),
                cancellationToken))
        {
            throw new ValidationAppException("A carry-forward rule with this name or code already exists.");
        }
    }

    private Task<LeaveCarryForwardRule> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.LeaveCarryForwardRules
            .AsNoTracking()
            .Include(x => x.LeaveType)
            .FirstAsync(x => x.Id == id, cancellationToken);
}
