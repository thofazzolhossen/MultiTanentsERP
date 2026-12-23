using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class EmployeeShiftAssignmentService : IEmployeeShiftAssignmentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeShiftAssignmentService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeShiftAssignmentDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await QueryAssignments()
            .AsNoTracking()
            .OrderByDescending(x => x.EffectiveFrom)
            .ThenByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<EmployeeShiftAssignmentDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await QueryAssignments()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public Task<AttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        AttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeShiftAssignmentDto> CreateAsync(
        EmployeeShiftAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureReferencesAsync(request, cancellationToken);
        await EnsureNoOverlapAsync(request, null, cancellationToken);

        var now = _clock.UtcNow;
        var entity = new EmployeeShiftAssignment
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);

        _db.EmployeeShiftAssignments.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeeShiftAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeShiftAssignments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeShiftAssignment), id);

        await EnsureReferencesAsync(request, cancellationToken);
        await EnsureNoOverlapAsync(request, id, cancellationToken);

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeShiftAssignments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeShiftAssignment), id);

        _db.EmployeeShiftAssignments.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<EmployeeShiftAssignment> QueryAssignments() =>
        _db.EmployeeShiftAssignments
            .Include(x => x.Employee)
            .Include(x => x.Shift)
            .Include(x => x.ShiftSchedule);

    private async Task EnsureReferencesAsync(
        EmployeeShiftAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await _db.Employees.AnyAsync(x => x.Id == request.EmployeeId, cancellationToken))
        {
            throw new ValidationAppException("Select a valid employee.");
        }

        if (!await _db.Shifts.AnyAsync(x => x.Id == request.ShiftId, cancellationToken))
        {
            throw new ValidationAppException("The selected shift no longer exists.");
        }

        if (request.ShiftScheduleId.HasValue)
        {
            var schedule = await _db.ShiftSchedules
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.ShiftScheduleId.Value, cancellationToken)
                ?? throw new ValidationAppException("The selected shift schedule no longer exists.");

            if (schedule.ShiftId != request.ShiftId)
            {
                throw new ValidationAppException("The selected schedule does not belong to the selected shift.");
            }
        }
    }

    private async Task EnsureNoOverlapAsync(
        EmployeeShiftAssignmentRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (!request.IsActive)
        {
            return;
        }

        var newFrom = request.EffectiveFrom.Date;
        var newTo = request.EffectiveTo?.Date;

        var existing = await _db.EmployeeShiftAssignments
            .AsNoTracking()
            .Where(x => x.EmployeeId == request.EmployeeId &&
                        x.IsActive &&
                        (excludeId == null || x.Id != excludeId.Value))
            .Select(x => new { x.EffectiveFrom, x.EffectiveTo })
            .ToListAsync(cancellationToken);

        var overlaps = existing.Any(x =>
            (!x.EffectiveTo.HasValue || x.EffectiveTo.Value.Date >= newFrom) &&
            (!newTo.HasValue || x.EffectiveFrom.Date <= newTo.Value));

        if (overlaps)
        {
            throw new ValidationAppException(
                "This employee already has an active shift assignment covering the selected date range.");
        }
    }
}
