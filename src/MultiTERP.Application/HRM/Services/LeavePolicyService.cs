using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeavePolicyService : ILeavePolicyService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeavePolicyService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeavePolicyDto>> GetAllAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await OrganizationScopeFilter
            .Apply(_db.LeavePolicies.AsNoTracking().Include(x => x.LeaveType), branchIds, departmentIds, sectionIds, employeeIds)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);

    public async Task<LeavePolicyDto> CreateAsync(
        LeavePolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureValidAsync(request, null, cancellationToken);

        if (request.IsDefault)
        {
            await ClearOtherDefaultsAsync(null, cancellationToken);
        }

        var now = _clock.UtcNow;
        var entity = new LeavePolicy
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);
        _db.LeavePolicies.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LeavePolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeavePolicies.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeavePolicy), id);

        await EnsureValidAsync(request, id, cancellationToken);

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
        var entity = await _db.LeavePolicies.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeavePolicy), id);

        if (await _db.LeaveApplications.AnyAsync(x => x.LeavePolicyId == id, cancellationToken) ||
            await _db.LeaveApprovalLevels.AnyAsync(x => x.LeavePolicyId == id, cancellationToken))
        {
            throw new ValidationAppException("This leave policy is referenced by leave applications or approval levels and cannot be deleted.");
        }

        _db.LeavePolicies.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureValidAsync(
        LeavePolicyRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();

        if (!await _db.LeaveTypes.AnyAsync(x => x.Id == request.LeaveTypeId, cancellationToken))
        {
            throw new ValidationAppException("The selected leave type no longer exists.");
        }

        if (await _db.LeavePolicies.AnyAsync(
                x => (excludeId == null || x.Id != excludeId.Value) && (x.Code == code || x.Name == name),
                cancellationToken))
        {
            throw new ValidationAppException("A leave policy with this name or code already exists.");
        }

        if (request.CarryForwardEnabled && request.MaxCarryForwardDays <= 0m)
        {
            throw new ValidationAppException("Enter the maximum carry-forward days when carry forward is enabled.");
        }

        if (request.EncashmentEnabled && request.MaxEncashmentDays <= 0m)
        {
            throw new ValidationAppException("Enter the maximum encashment days when encashment is enabled.");
        }
    }

    private async Task ClearOtherDefaultsAsync(Guid? excludeId, CancellationToken cancellationToken)
    {
        var others = await _db.LeavePolicies
            .Where(x => x.IsDefault && (excludeId == null || x.Id != excludeId.Value))
            .ToListAsync(cancellationToken);

        foreach (var other in others)
        {
            other.IsDefault = false;
        }
    }

    private Task<LeavePolicy> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.LeavePolicies
            .AsNoTracking()
            .Include(x => x.LeaveType)
            .FirstAsync(x => x.Id == id, cancellationToken);
}
