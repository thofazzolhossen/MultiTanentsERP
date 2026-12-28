using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveAdjustmentService : ILeaveAdjustmentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveAdjustmentService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveAdjustmentDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.LeaveAdjustments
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

        query = OrganizationScopeFilter.Apply(
            query,
            branchIds,
            departmentIds,
            sectionIds,
            OrganizationScopeFilter.Combine(employeeId, employeeIds));

        var rows = await query
            .OrderByDescending(x => x.CreationTime)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);

    public async Task<LeaveAdjustmentDto> CreateAsync(
        LeaveAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.AdjustmentDays == 0m)
        {
            throw new ValidationAppException("Adjustment days cannot be zero.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new ValidationAppException("Enter the adjustment reason.");
        }

        if (!await _db.Employees.AnyAsync(x => x.Id == request.EmployeeId, cancellationToken))
        {
            throw new ValidationAppException("The selected employee no longer exists.");
        }

        if (!await _db.LeaveTypes.AnyAsync(x => x.Id == request.LeaveTypeId, cancellationToken))
        {
            throw new ValidationAppException("The selected leave type no longer exists.");
        }

        var current = await LeaveBalanceCalculator.GetRemainingAsync(
            _db,
            request.EmployeeId,
            request.LeaveTypeId,
            request.LeaveYear,
            cancellationToken);

        var newBalance = current + request.AdjustmentDays;
        if (newBalance < 0m)
        {
            throw new ValidationAppException(
                $"Leave balance cannot go below zero. Available balance is {current:0.##} day(s).");
        }

        if (newBalance > 365m)
        {
            throw new ValidationAppException("Leave balance cannot exceed 365 days.");
        }

        var now = _clock.UtcNow;
        var entity = new LeaveAdjustment
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = request.EmployeeId,
            LeaveTypeId = request.LeaveTypeId,
            LeaveYear = request.LeaveYear,
            AdjustmentDays = request.AdjustmentDays,
            PreviousBalance = current,
            NewBalance = newBalance,
            Reason = request.Reason.Trim(),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        entity.ApplyOrganizationScope(request);

        _db.LeaveAdjustments.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        var created = await _db.LeaveAdjustments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.LeaveType)
            .FirstAsync(x => x.Id == entity.Id, cancellationToken);

        return created.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveAdjustments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveAdjustment), id);

        var current = await LeaveBalanceCalculator.GetRemainingAsync(
            _db,
            entity.EmployeeId,
            entity.LeaveTypeId,
            entity.LeaveYear,
            cancellationToken);

        var restored = current - entity.AdjustmentDays;
        if (restored < 0m)
        {
            throw new ValidationAppException(
                "Cannot reverse this adjustment because the leave balance would fall below zero.");
        }

        _db.LeaveAdjustments.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
