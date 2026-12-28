using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class OvertimeAdjustmentService : IOvertimeAdjustmentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public OvertimeAdjustmentService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<OvertimeAdjustmentDto>> GetAllAsync(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _db.OvertimeAdjustments
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.OvertimeEntry)
            .AsQueryable();

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        }

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            query = query.Where(x => x.OvertimeDate >= from);
        }

        if (toDate.HasValue)
        {
            var to = toDate.Value.Date;
            query = query.Where(x => x.OvertimeDate <= to);
        }

        var rows = await query
            .OrderByDescending(x => x.OvertimeDate)
            .ThenByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<OvertimeAdjustmentEntryOptionDto>> GetEntriesAsync(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _db.OvertimeEntries
            .AsNoTracking()
            .Include(x => x.Employee)
            .AsQueryable();

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        }

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            query = query.Where(x => x.OvertimeDate >= from);
        }

        if (toDate.HasValue)
        {
            var to = toDate.Value.Date;
            query = query.Where(x => x.OvertimeDate <= to);
        }

        var rows = await query
            .OrderByDescending(x => x.OvertimeDate)
            .ThenBy(x => x.EmployeeId)
            .Take(1000)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToOptionDto()).ToList();
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<OvertimeAdjustmentDto> CreateAsync(
        OvertimeAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.AdjustmentMinutes == 0)
        {
            throw new ValidationAppException("Adjustment minutes cannot be zero.");
        }

        if (request.AdjustmentMinutes < -1440 || request.AdjustmentMinutes > 1440)
        {
            throw new ValidationAppException("Adjustment minutes must be between -1440 and 1440.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new ValidationAppException("Enter the adjustment reason.");
        }

        var entry = await _db.OvertimeEntries
            .FirstOrDefaultAsync(x => x.Id == request.OvertimeEntryId, cancellationToken)
            ?? throw new ValidationAppException("The selected overtime entry no longer exists.");

        var newMinutes = entry.Minutes + request.AdjustmentMinutes;
        if (newMinutes < 0)
        {
            throw new ValidationAppException("Overtime minutes cannot go below zero.");
        }

        if (newMinutes > 1440)
        {
            throw new ValidationAppException("Overtime minutes cannot exceed 1440.");
        }

        var now = _clock.UtcNow;
        var adjustment = new OvertimeAdjustment
        {
            TenantId = entry.TenantId,
            OvertimeEntryId = entry.Id,
            EmployeeId = entry.EmployeeId,
            OvertimeDate = entry.OvertimeDate,
            AdjustmentMinutes = request.AdjustmentMinutes,
            PreviousMinutes = entry.Minutes,
            NewMinutes = newMinutes,
            Reason = request.Reason.Trim(),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        entry.Minutes = newMinutes;
        entry.ResetCalculation();
        entry.LastModificationTime = now;
        entry.LastModifierId = _currentUser.UserId;
        entry.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        adjustment.ApplyOrganizationScope(request);

        _db.OvertimeAdjustments.Add(adjustment);
        await _db.SaveChangesAsync(cancellationToken);

        var created = await _db.OvertimeAdjustments
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.OvertimeEntry)
            .FirstAsync(x => x.Id == adjustment.Id, cancellationToken);

        return created.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var adjustment = await _db.OvertimeAdjustments
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(OvertimeAdjustment), id);

        var entry = await _db.OvertimeEntries
            .FirstOrDefaultAsync(x => x.Id == adjustment.OvertimeEntryId, cancellationToken)
            ?? throw new ValidationAppException("The linked overtime entry no longer exists.");

        if (entry.Minutes != adjustment.NewMinutes)
        {
            throw new ValidationAppException(
                "Cannot reverse this adjustment because the overtime entry has changed since it was applied.");
        }

        entry.Minutes = adjustment.PreviousMinutes;
        entry.ResetCalculation();
        entry.LastModificationTime = _clock.UtcNow;
        entry.LastModifierId = _currentUser.UserId;
        entry.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        _db.OvertimeAdjustments.Remove(adjustment);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
