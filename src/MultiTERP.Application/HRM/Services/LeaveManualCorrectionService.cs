using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveManualCorrectionService : ILeaveManualCorrectionService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveManualCorrectionService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveManualCorrectionDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.LeaveManualCorrections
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
            .OrderByDescending(x => x.CorrectionDate)
            .ThenByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);

    public async Task<LeaveManualCorrectionDto> CreateAsync(
        LeaveManualCorrectionRequest request,
        CancellationToken cancellationToken = default)
    {
        RequireCorrected(request.CorrectedBalance);
        RequireReason(request.Reason);
        await EnsureReferencesAsync(request, cancellationToken);

        var current = await LeaveBalanceCalculator.GetRemainingAsync(
            _db,
            request.EmployeeId,
            request.LeaveTypeId,
            request.LeaveYear,
            cancellationToken);
        var delta = request.CorrectedBalance - current;
        if (delta == 0m)
        {
            throw new ValidationAppException("Enter a corrected balance that differs from the current balance.");
        }

        var entity = new LeaveManualCorrection
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            PreviousBalance = current,
            CorrectedBalance = request.CorrectedBalance,
            AdjustmentDays = delta,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);
        _db.LeaveManualCorrections.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LeaveManualCorrectionRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveManualCorrections.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveManualCorrection), id);

        RequireCorrected(request.CorrectedBalance);
        RequireReason(request.Reason);
        await EnsureReferencesAsync(request, cancellationToken);

        var oldKey = (entity.EmployeeId, entity.LeaveTypeId, entity.LeaveYear);
        var newKey = (request.EmployeeId, request.LeaveTypeId, request.LeaveYear);

        decimal baseBalance;
        if (oldKey == newKey)
        {
            var current = await LeaveBalanceCalculator.GetRemainingAsync(
                _db,
                entity.EmployeeId,
                entity.LeaveTypeId,
                entity.LeaveYear,
                cancellationToken);
            baseBalance = current - entity.AdjustmentDays;
        }
        else
        {
            var oldCurrent = await LeaveBalanceCalculator.GetRemainingAsync(
                _db,
                entity.EmployeeId,
                entity.LeaveTypeId,
                entity.LeaveYear,
                cancellationToken);
            if (oldCurrent - entity.AdjustmentDays < 0m)
            {
                throw new ValidationAppException(
                    "Cannot move this correction because the original leave balance would fall below zero.");
            }

            baseBalance = await LeaveBalanceCalculator.GetRemainingAsync(
                _db,
                request.EmployeeId,
                request.LeaveTypeId,
                request.LeaveYear,
                cancellationToken);
        }

        var delta = request.CorrectedBalance - baseBalance;
        if (delta == 0m)
        {
            throw new ValidationAppException("Enter a corrected balance that differs from the current balance.");
        }

        entity.Apply(request);
        entity.PreviousBalance = baseBalance;
        entity.CorrectedBalance = request.CorrectedBalance;
        entity.AdjustmentDays = delta;
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveManualCorrections.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveManualCorrection), id);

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
                "Cannot delete this correction because the leave balance would fall below zero.");
        }

        _db.LeaveManualCorrections.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureReferencesAsync(
        LeaveManualCorrectionRequest request,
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

    private static void RequireCorrected(decimal correctedBalance)
    {
        if (correctedBalance < 0m || correctedBalance > 365m)
        {
            throw new ValidationAppException("Corrected balance must be between 0 and 365 days.");
        }
    }

    private static void RequireReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationAppException("Enter the correction reason.");
        }
    }

    private Task<LeaveManualCorrection> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.LeaveManualCorrections
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.LeaveType)
            .FirstAsync(x => x.Id == id, cancellationToken);
}
