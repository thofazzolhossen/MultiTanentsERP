using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveSetupService : ILeaveSetupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveSetupService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveTypeDto>> GetTypesAsync(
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

    public async Task<IReadOnlyList<LeavePolicyDto>> GetPoliciesAsync(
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

    public Task<IReadOnlyList<LeavePolicyDto>> GetCarryForwardRulesAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default) =>
        GetPoliciesAsync(branchIds, departmentIds, sectionIds, employeeIds, cancellationToken);

    public Task<IReadOnlyList<LeavePolicyDto>> GetEncashmentRulesAsync(
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default) =>
        GetPoliciesAsync(branchIds, departmentIds, sectionIds, employeeIds, cancellationToken);

    public async Task<IReadOnlyList<LeaveEntitlementDto>> GetEntitlementsAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.LeaveEntitlements
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .AsQueryable();

        if (leaveYear.HasValue)
        {
            query = query.Where(x => x.LeaveYear == leaveYear.Value);
        }

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        }

        if (leaveTypeId.HasValue && leaveTypeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.LeaveTypeId == leaveTypeId.Value);
        }

        query = OrganizationScopeFilter.Apply(
            query,
            branchIds,
            departmentIds,
            sectionIds,
            OrganizationScopeFilter.Combine(employeeId, employeeIds));

        var rows = await query
            .OrderByDescending(x => x.LeaveYear)
            .ThenBy(x => x.Employee!.EmployeeNo)
            .ThenBy(x => x.LeaveType!.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);

    public async Task<LeaveTypeDto> CreateTypeAsync(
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

    public async Task UpdateTypeAsync(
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

    public async Task DeleteTypeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveType), id);

        var inUse = await _db.LeavePolicies.AnyAsync(x => x.LeaveTypeId == id, cancellationToken) ||
                    await _db.LeaveEntitlements.AnyAsync(x => x.LeaveTypeId == id, cancellationToken) ||
                    await _db.LeaveOpeningBalances.AnyAsync(x => x.LeaveTypeId == id, cancellationToken) ||
                    await _db.LeaveApplications.AnyAsync(x => x.LeaveTypeId == id, cancellationToken) ||
                    await _db.LeaveAdjustments.AnyAsync(x => x.LeaveTypeId == id, cancellationToken);

        if (inUse)
        {
            throw new ValidationAppException("This leave type is referenced by policies, balances or applications and cannot be deleted.");
        }

        _db.LeaveTypes.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<LeavePolicyDto> CreatePolicyAsync(
        LeavePolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsurePolicyValidAsync(request, null, cancellationToken);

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
        return (await LoadPolicyAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdatePolicyAsync(
        Guid id,
        LeavePolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeavePolicies.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeavePolicy), id);

        await EnsurePolicyValidAsync(request, id, cancellationToken);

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

    public async Task DeletePolicyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeavePolicies.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeavePolicy), id);

        if (await _db.LeaveApplications.AnyAsync(x => x.LeavePolicyId == id, cancellationToken))
        {
            throw new ValidationAppException("This leave policy is referenced by leave applications and cannot be deleted.");
        }

        _db.LeavePolicies.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<LeaveEntitlementDto> CreateEntitlementAsync(
        LeaveEntitlementRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureEntitlementValidAsync(request, null, cancellationToken);

        var now = _clock.UtcNow;
        var entity = new LeaveEntitlement
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = request.EmployeeId,
            LeaveTypeId = request.LeaveTypeId,
            LeaveYear = request.LeaveYear,
            EntitledDays = request.EntitledDays,
            Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim(),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request, allowAll: true);

        _db.LeaveEntitlements.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadEntitlementAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateEntitlementAsync(
        Guid id,
        LeaveEntitlementRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveEntitlements.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveEntitlement), id);

        await EnsureEntitlementValidAsync(request, id, cancellationToken);

        entity.EmployeeId = request.EmployeeId;
        entity.LeaveTypeId = request.LeaveTypeId;
        entity.LeaveYear = request.LeaveYear;
        entity.EntitledDays = request.EntitledDays;
        entity.Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();
        entity.ApplyOrganizationScope(request, allowAll: true);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteEntitlementAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveEntitlements.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveEntitlement), id);

        _db.LeaveEntitlements.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsurePolicyValidAsync(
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
                x => (excludeId == null || x.Id != excludeId.Value) &&
                     (x.Code == code || x.Name == name),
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

    private async Task EnsureEntitlementValidAsync(
        LeaveEntitlementRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (!await _db.Employees.AnyAsync(x => x.Id == request.EmployeeId, cancellationToken))
        {
            throw new ValidationAppException("The selected employee no longer exists.");
        }

        if (!await _db.LeaveTypes.AnyAsync(x => x.Id == request.LeaveTypeId, cancellationToken))
        {
            throw new ValidationAppException("The selected leave type no longer exists.");
        }

        if (await _db.LeaveEntitlements.AnyAsync(
                x => (excludeId == null || x.Id != excludeId.Value) &&
                     x.EmployeeId == request.EmployeeId &&
                     x.LeaveTypeId == request.LeaveTypeId &&
                     x.LeaveYear == request.LeaveYear,
                cancellationToken))
        {
            throw new ValidationAppException(
                $"A leave entitlement already exists for this employee, leave type and year {request.LeaveYear}.");
        }
    }

    private async Task<LeavePolicy> LoadPolicyAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.LeavePolicies
            .AsNoTracking()
            .Include(x => x.LeaveType)
            .FirstAsync(x => x.Id == id, cancellationToken);

    private async Task<LeaveEntitlement> LoadEntitlementAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.LeaveEntitlements
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .FirstAsync(x => x.Id == id, cancellationToken);
}
