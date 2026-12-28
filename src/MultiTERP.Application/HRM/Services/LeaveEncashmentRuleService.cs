using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveEncashmentRuleService : ILeaveEncashmentRuleService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveEncashmentRuleService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveEncashmentRuleDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await OrganizationScopeFilter
            .Apply(_db.LeaveEncashmentRules.AsNoTracking().Include(x => x.LeaveType), branchIds, departmentIds, sectionIds, employeeIds)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);

    public async Task<LeaveEncashmentRuleDto> CreateAsync(
        LeaveEncashmentRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureValidAsync(request, null, cancellationToken);

        var entity = new LeaveEncashmentRule
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);
        _db.LeaveEncashmentRules.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LeaveEncashmentRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveEncashmentRules.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveEncashmentRule), id);

        await EnsureValidAsync(request, id, cancellationToken);

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveEncashmentRules.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveEncashmentRule), id);

        _db.LeaveEncashmentRules.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureValidAsync(
        LeaveEncashmentRuleRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (!await _db.LeaveTypes.AnyAsync(x => x.Id == request.LeaveTypeId, cancellationToken))
        {
            throw new ValidationAppException("The selected leave type no longer exists.");
        }

        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        if (await _db.LeaveEncashmentRules.AnyAsync(
                x => (excludeId == null || x.Id != excludeId.Value) && (x.Code == code || x.Name == name),
                cancellationToken))
        {
            throw new ValidationAppException("An encashment rule with this name or code already exists.");
        }
    }

    private Task<LeaveEncashmentRule> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.LeaveEncashmentRules
            .AsNoTracking()
            .Include(x => x.LeaveType)
            .FirstAsync(x => x.Id == id, cancellationToken);
}
