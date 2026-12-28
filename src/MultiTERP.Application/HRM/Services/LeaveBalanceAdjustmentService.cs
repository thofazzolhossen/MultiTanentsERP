using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveBalanceAdjustmentService : ILeaveBalanceAdjustmentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveBalanceAdjustmentService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveBalanceAdjustmentDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        string? adjustmentType,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.LeaveBalanceAdjustments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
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

        if (!string.IsNullOrWhiteSpace(adjustmentType) &&
            !string.Equals(adjustmentType.Trim(), "All", StringComparison.OrdinalIgnoreCase) &&
            LeaveAdjustmentTypeValues.TryCanonicalize(adjustmentType, out var canonicalType))
        {
            query = query.Where(x => x.AdjustmentType == canonicalType);
        }

        query = OrganizationScopeFilter.Apply(
            query,
            branchIds,
            departmentIds,
            sectionIds,
            OrganizationScopeFilter.Combine(employeeId, employeeIds));

        var rows = await query
            .OrderByDescending(x => x.AdjustmentDate)
            .ThenByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);

    public async Task<LeaveBalanceAdjustmentDto> CreateAsync(
        LeaveBalanceAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var type = RequireType(request.AdjustmentType);
        var days = RequireDays(request.Days);
        RequireReason(request.Reason);
        await EnsureReferencesAsync(request, cancellationToken);

        var current = await LeaveBalanceCalculator.GetRemainingAsync(
            _db,
            request.EmployeeId,
            request.LeaveTypeId,
            request.LeaveYear,
            cancellationToken);
        var newBalance = ApplyDelta(current, type, days);

        var entity = new LeaveBalanceAdjustment
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            AdjustmentType = type,
            PreviousBalance = current,
            NewBalance = newBalance,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);
        entity.AdjustmentType = type;
        _db.LeaveBalanceAdjustments.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LeaveBalanceAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveBalanceAdjustments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveBalanceAdjustment), id);

        var type = RequireType(request.AdjustmentType);
        var days = RequireDays(request.Days);
        RequireReason(request.Reason);
        await EnsureReferencesAsync(request, cancellationToken);

        var oldKey = (entity.EmployeeId, entity.LeaveTypeId, entity.LeaveYear);
        var newKey = (request.EmployeeId, request.LeaveTypeId, request.LeaveYear);
        var oldDelta = SignedDelta(entity.AdjustmentType, entity.Days);

        decimal baseBalance;
        if (oldKey == newKey)
        {
            var current = await LeaveBalanceCalculator.GetRemainingAsync(
                _db,
                entity.EmployeeId,
                entity.LeaveTypeId,
                entity.LeaveYear,
                cancellationToken);
            baseBalance = current - oldDelta;
        }
        else
        {
            var oldCurrent = await LeaveBalanceCalculator.GetRemainingAsync(
                _db,
                entity.EmployeeId,
                entity.LeaveTypeId,
                entity.LeaveYear,
                cancellationToken);
            if (oldCurrent - oldDelta < 0m)
            {
                throw new ValidationAppException(
                    "Cannot move this adjustment because the original leave balance would fall below zero.");
            }

            baseBalance = await LeaveBalanceCalculator.GetRemainingAsync(
                _db,
                request.EmployeeId,
                request.LeaveTypeId,
                request.LeaveYear,
                cancellationToken);
        }

        var newBalance = ApplyDelta(baseBalance, type, days);

        entity.Apply(request);
        entity.AdjustmentType = type;
        entity.PreviousBalance = baseBalance;
        entity.NewBalance = newBalance;
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveBalanceAdjustments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveBalanceAdjustment), id);

        var current = await LeaveBalanceCalculator.GetRemainingAsync(
            _db,
            entity.EmployeeId,
            entity.LeaveTypeId,
            entity.LeaveYear,
            cancellationToken);
        var restored = current - SignedDelta(entity.AdjustmentType, entity.Days);
        if (restored < 0m)
        {
            throw new ValidationAppException(
                "Cannot delete this adjustment because the leave balance would fall below zero.");
        }

        _db.LeaveBalanceAdjustments.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureReferencesAsync(
        LeaveBalanceAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        LeaveRequestGuards.RequireYear(request.LeaveYear);

        if (!await _db.Employees.AnyAsync(x => x.Id == request.EmployeeId, cancellationToken))
        {
            throw new ValidationAppException("The selected employee no longer exists.");
        }

        if (!await _db.LeaveTypes.AnyAsync(x => x.Id == request.LeaveTypeId, cancellationToken))
        {
            throw new ValidationAppException("The selected leave type no longer exists.");
        }
    }

    private static string RequireType(string? adjustmentType)
    {
        if (string.IsNullOrWhiteSpace(adjustmentType) ||
            !LeaveAdjustmentTypeValues.TryCanonicalize(adjustmentType, out var canonical) ||
            !LeaveAdjustmentTypeValues.BalanceTypes.Contains(canonical))
        {
            throw new ValidationAppException("Select Add or Deduct.");
        }

        return canonical;
    }

    private static decimal RequireDays(decimal days)
    {
        if (days <= 0m)
        {
            throw new ValidationAppException("Enter adjustment days greater than zero.");
        }

        if (days > 365m)
        {
            throw new ValidationAppException("Adjustment days cannot exceed 365 days.");
        }

        return days;
    }

    private static void RequireReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationAppException("Enter the adjustment reason.");
        }
    }

    private static decimal SignedDelta(string type, decimal days) =>
        string.Equals(type, LeaveAdjustmentTypeValues.Deduct, StringComparison.OrdinalIgnoreCase) ? -days : days;

    private static decimal ApplyDelta(decimal current, string type, decimal days)
    {
        var newBalance = current + (type == LeaveAdjustmentTypeValues.Deduct ? -days : days);
        if (newBalance < 0m)
        {
            throw new ValidationAppException(
                $"Leave balance cannot go below zero. Available balance is {current:0.##} day(s).");
        }

        if (newBalance > 365m)
        {
            throw new ValidationAppException("Leave balance cannot exceed 365 days.");
        }

        return newBalance;
    }

    private Task<LeaveBalanceAdjustment> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.LeaveBalanceAdjustments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.LeaveType)
            .FirstAsync(x => x.Id == id, cancellationToken);
}
