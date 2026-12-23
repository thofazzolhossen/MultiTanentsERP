using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class AttendanceRegularizationService : IAttendanceRegularizationService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public AttendanceRegularizationService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<AttendanceRegularizationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var query = _db.AttendanceRegularizations
            .AsNoTracking()
            .Include(x => x.Employee)
            .AsQueryable();

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            !string.Equals(status.Trim(), "All", StringComparison.OrdinalIgnoreCase))
        {
            var canonical = CanonicalRequestStatus(status);
            query = query.Where(x => x.Status == canonical);
        }

        var rows = await query
            .OrderBy(x => x.Status == "Pending" ? 0 : 1)
            .ThenByDescending(x => x.AttendanceDate)
            .ThenBy(x => x.EmployeeId)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<AttendanceRegularizationDto?> GetAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceRegularizations
            .AsNoTracking()
            .Include(x => x.Employee)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity?.ToDto();
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<AttendanceRegularizationDto> CreateAsync(
        AttendanceRegularizationRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureValidAsync(request, cancellationToken);

        if (await _db.AttendanceRegularizations.AnyAsync(
                x => x.EmployeeId == request.EmployeeId &&
                     x.AttendanceDate == request.AttendanceDate.Date &&
                     x.Status == "Pending",
                cancellationToken))
        {
            throw new ValidationAppException(
                $"A pending regularization request already exists for this employee on {request.AttendanceDate:yyyy-MM-dd}.");
        }

        var now = _clock.UtcNow;
        var entity = new AttendanceRegularization
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N"),
            Status = "Pending"
        };
        entity.Apply(request);

        _db.AttendanceRegularizations.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        AttendanceRegularizationRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceRegularizations
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRegularization), id);

        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending regularization requests can be updated.");
        }

        await EnsureValidAsync(request, cancellationToken);

        if (await _db.AttendanceRegularizations.AnyAsync(
                x => x.Id != id &&
                     x.EmployeeId == request.EmployeeId &&
                     x.AttendanceDate == request.AttendanceDate.Date &&
                     x.Status == "Pending",
                cancellationToken))
        {
            throw new ValidationAppException(
                $"A pending regularization request already exists for this employee on {request.AttendanceDate:yyyy-MM-dd}.");
        }

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceRegularizations
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRegularization), id);

        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending regularization requests can be deleted.");
        }

        _db.AttendanceRegularizations.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureValidAsync(
        AttendanceRegularizationRequest request,
        CancellationToken cancellationToken)
    {
        if (request.AttendanceDate.Date == default)
        {
            throw new ValidationAppException("Select the attendance date.");
        }

        if (!await _db.Employees.AnyAsync(e => e.Id == request.EmployeeId, cancellationToken))
        {
            throw new ValidationAppException("The selected employee no longer exists.");
        }

        if (request.RequestedCheckIn.HasValue &&
            request.RequestedCheckOut.HasValue &&
            request.RequestedCheckOut.Value <= request.RequestedCheckIn.Value)
        {
            throw new ValidationAppException("Requested check-out time must be after requested check-in time.");
        }
    }

    internal static string CanonicalRequestStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return "Pending";
        }

        var key = status.Trim();
        if (string.Equals(key, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            return "Approved";
        }

        if (string.Equals(key, "Rejected", StringComparison.OrdinalIgnoreCase))
        {
            return "Rejected";
        }

        return "Pending";
    }
}
