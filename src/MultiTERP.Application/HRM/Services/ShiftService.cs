using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class ShiftService : IShiftService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public ShiftService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ShiftDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var shifts = await _db.Shifts
            .AsNoTracking()
            .OrderBy(s => s.StartTime)
            .ThenBy(s => s.Name)
            .ToListAsync(cancellationToken);

        return shifts.Select(s => s.ToDto()).ToList();
    }

    public async Task<ShiftDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var shift = await _db.Shifts
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        return shift?.ToDto();
    }

    public async Task<ShiftDto> CreateAsync(ShiftRequest request, CancellationToken cancellationToken = default)
    {
        var (startTime, endTime) = RequireTimes(request);

        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.Shifts.AnyAsync(s => s.Code == code, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Shift code '{code}' already exists.");
        }

        var shift = new Shift
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        shift.Apply(request, startTime, endTime);

        _db.Shifts.Add(shift);
        await _db.SaveChangesAsync(cancellationToken);

        return shift.ToDto();
    }

    public async Task UpdateAsync(Guid id, ShiftRequest request, CancellationToken cancellationToken = default)
    {
        var shift = await _db.Shifts.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Shift), id);

        var (startTime, endTime) = RequireTimes(request);

        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.Shifts
            .AnyAsync(s => s.Code == code && s.Id != id, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Shift code '{code}' already exists.");
        }

        shift.Apply(request, startTime, endTime);
        shift.LastModificationTime = _clock.UtcNow;
        shift.LastModifierId = _currentUser.UserId;
        shift.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var shift = await _db.Shifts.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Shift), id);

        if (await _db.ShiftSchedules.AnyAsync(s => s.ShiftId == id, cancellationToken))
        {
            throw new ValidationAppException("Delete the shift schedules linked to this shift first.");
        }

        if (await _db.EmployeeShiftAssignments.AnyAsync(a => a.ShiftId == id, cancellationToken))
        {
            throw new ValidationAppException("This shift is assigned to employees and cannot be deleted.");
        }

        if (await _db.ShiftRotationItems.AnyAsync(i => i.ShiftId == id, cancellationToken))
        {
            throw new ValidationAppException("This shift is used in a shift rotation and cannot be deleted.");
        }

        if (await _db.AttendanceRecords.AnyAsync(r => r.ShiftId == id, cancellationToken))
        {
            throw new ValidationAppException("This shift is referenced by attendance records and cannot be deleted.");
        }

        _db.Shifts.Remove(shift);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static (TimeSpan StartTime, TimeSpan EndTime) RequireTimes(ShiftRequest request)
    {
        if (request.StartTime is null)
        {
            throw new ValidationAppException("Start time is required.");
        }

        if (request.EndTime is null)
        {
            throw new ValidationAppException("End time is required.");
        }

        var startTime = request.StartTime.Value;
        var endTime = request.EndTime.Value;
        if (startTime < TimeSpan.Zero || startTime >= TimeSpan.FromDays(1) ||
            endTime < TimeSpan.Zero || endTime >= TimeSpan.FromDays(1))
        {
            throw new ValidationAppException("Shift times must be between 00:00 and 23:59.");
        }

        if (startTime == endTime)
        {
            throw new ValidationAppException("End time must be different from start time.");
        }

        return (startTime, endTime);
    }
}
