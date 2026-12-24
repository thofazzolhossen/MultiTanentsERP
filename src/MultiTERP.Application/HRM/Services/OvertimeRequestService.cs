using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class OvertimeRequestService : IOvertimeRequestService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public OvertimeRequestService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<OvertimeRequestDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _db.OvertimeRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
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

        if (!string.IsNullOrWhiteSpace(status) &&
            !string.Equals(status.Trim(), "All", StringComparison.OrdinalIgnoreCase))
        {
            var canonical = OvertimeApprovalService.CanonicalRequestStatus(status);
            query = query.Where(x => x.Status == canonical);
        }

        var rows = await query
            .OrderBy(x => x.Status == "Pending" ? 0 : 1)
            .ThenByDescending(x => x.OvertimeDate)
            .ThenBy(x => x.EmployeeId)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<OvertimeRequestDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.OvertimeRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity?.ToDto();
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<OvertimeRequestDto> CreateAsync(
        OvertimeRequestRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureValidAsync(request, cancellationToken);

        if (await _db.OvertimeRequests.AnyAsync(
                x => x.EmployeeId == request.EmployeeId &&
                     x.OvertimeDate == request.OvertimeDate.Date &&
                     x.Status == "Pending",
                cancellationToken))
        {
            throw new ValidationAppException(
                $"A pending overtime request already exists for this employee on {request.OvertimeDate:yyyy-MM-dd}.");
        }

        var now = _clock.UtcNow;
        var entity = new OvertimeRequest
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N"),
            Status = "Pending"
        };
        entity.Apply(request);

        _db.OvertimeRequests.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        OvertimeRequestRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.OvertimeRequests
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(OvertimeRequest), id);

        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending overtime requests can be updated.");
        }

        await EnsureValidAsync(request, cancellationToken);

        if (await _db.OvertimeRequests.AnyAsync(
                x => x.Id != id &&
                     x.EmployeeId == request.EmployeeId &&
                     x.OvertimeDate == request.OvertimeDate.Date &&
                     x.Status == "Pending",
                cancellationToken))
        {
            throw new ValidationAppException(
                $"A pending overtime request already exists for this employee on {request.OvertimeDate:yyyy-MM-dd}.");
        }

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.OvertimeRequests
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(OvertimeRequest), id);

        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending overtime requests can be deleted.");
        }

        _db.OvertimeRequests.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureValidAsync(OvertimeRequestRequest request, CancellationToken cancellationToken)
    {
        if (request.OvertimeDate.Date == default)
        {
            throw new ValidationAppException("Select the overtime date.");
        }

        if (!OvertimeTypeValues.TryCanonicalize(request.OvertimeType, out _))
        {
            throw new ValidationAppException("Select a valid overtime type.");
        }

        if (request.RequestedMinutes < 1 || request.RequestedMinutes > 1440)
        {
            throw new ValidationAppException("Requested overtime minutes must be between 1 and 1440.");
        }

        if (request.StartTime.HasValue &&
            request.EndTime.HasValue &&
            request.EndTime.Value <= request.StartTime.Value)
        {
            throw new ValidationAppException("End time must be after start time.");
        }

        if (!await _db.Employees.AnyAsync(e => e.Id == request.EmployeeId, cancellationToken))
        {
            throw new ValidationAppException("The selected employee no longer exists.");
        }
    }
}

public sealed class OvertimeEntryService : IOvertimeEntryService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public OvertimeEntryService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<OvertimeEntryDto>> GetAllAsync(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _db.OvertimeEntries
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Policy)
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
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<OvertimeEntryDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.OvertimeEntries
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Policy)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity?.ToDto();
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<OvertimeEntryDto> CreateAsync(
        OvertimeEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureValidAsync(request, cancellationToken);

        if (await _db.OvertimeEntries.AnyAsync(
                x => x.EmployeeId == request.EmployeeId &&
                     x.OvertimeDate == request.OvertimeDate.Date,
                cancellationToken))
        {
            throw new ValidationAppException(
                $"An overtime entry already exists for this employee on {request.OvertimeDate:yyyy-MM-dd}.");
        }

        var now = _clock.UtcNow;
        var entity = new OvertimeEntry
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N"),
            Source = "Manual"
        };
        entity.Apply(request);

        _db.OvertimeEntries.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        OvertimeEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.OvertimeEntries
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(OvertimeEntry), id);

        await EnsureValidAsync(request, cancellationToken);

        if (await _db.OvertimeEntries.AnyAsync(
                x => x.Id != id &&
                     x.EmployeeId == request.EmployeeId &&
                     x.OvertimeDate == request.OvertimeDate.Date,
                cancellationToken))
        {
            throw new ValidationAppException(
                $"An overtime entry already exists for this employee on {request.OvertimeDate:yyyy-MM-dd}.");
        }

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.OvertimeEntries
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(OvertimeEntry), id);

        if (await _db.OvertimeAdjustments.AnyAsync(x => x.OvertimeEntryId == id, cancellationToken))
        {
            throw new ValidationAppException(
                "Delete the overtime adjustments for this entry before deleting the entry.");
        }

        _db.OvertimeEntries.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureValidAsync(OvertimeEntryRequest request, CancellationToken cancellationToken)
    {
        if (request.OvertimeDate.Date == default)
        {
            throw new ValidationAppException("Select the overtime date.");
        }

        if (!OvertimeTypeValues.TryCanonicalize(request.OvertimeType, out _))
        {
            throw new ValidationAppException("Select a valid overtime type.");
        }

        if (request.Minutes < 1 || request.Minutes > 1440)
        {
            throw new ValidationAppException("Overtime minutes must be between 1 and 1440.");
        }

        if (!await _db.Employees.AnyAsync(e => e.Id == request.EmployeeId, cancellationToken))
        {
            throw new ValidationAppException("The selected employee no longer exists.");
        }
    }
}
