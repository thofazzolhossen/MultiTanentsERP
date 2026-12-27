using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class EmployeeCheckInOutService : IEmployeeCheckInOutService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeCheckInOutService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<AttendancePunchDto>> GetAllAsync(
        Guid? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        string? punchType,
        CancellationToken cancellationToken = default)
    {
        var query = _db.AttendancePunches
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.Device)
            .Include(x => x.Location)
            .AsQueryable();

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        }

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            query = query.Where(x => x.PunchTime >= from);
        }

        if (toDate.HasValue)
        {
            var to = toDate.Value.Date.AddDays(1);
            query = query.Where(x => x.PunchTime < to);
        }

        if (!string.IsNullOrWhiteSpace(punchType) &&
            DailyAttendanceMappings.TryCanonicalPunchType(punchType, out var canonicalPunch))
        {
            query = query.Where(x => x.PunchType == canonicalPunch);
        }

        var rows = await query
            .OrderByDescending(x => x.PunchTime)
            .ThenBy(x => x.EmployeeId)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<AttendancePunchDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendancePunches
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.Device)
            .Include(x => x.Location)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity?.ToDto();
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<AttendancePunchDto> CreateAsync(
        AttendancePunchRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.PunchTime == default)
        {
            throw new ValidationAppException("Enter the punch time.");
        }

        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");

        var punchType = DailyAttendanceMappings.TryCanonicalPunchType(request.PunchType, out var canonicalPunch)
            ? canonicalPunch
            : "CheckIn";
        var source = AttendanceSourceValues.TryCanonicalize(request.Source, out var canonicalSource)
            ? canonicalSource
            : AttendanceSourceValues.Manual;

        if (request.DeviceId.HasValue &&
            !await _db.AttendanceDevices.AnyAsync(x => x.Id == request.DeviceId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected device no longer exists.");
        }

        if (request.LocationId.HasValue &&
            !await _db.AttendanceLocations.AnyAsync(x => x.Id == request.LocationId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected location no longer exists.");
        }

        if (await _db.AttendancePunches.AnyAsync(
                x => x.EmployeeId == employee.Id && x.PunchTime == request.PunchTime && x.PunchType == punchType,
                cancellationToken))
        {
            throw new ValidationAppException("A matching punch already exists for this employee.");
        }

        var now = _clock.UtcNow;
        var entity = new AttendancePunch
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);
        entity.ApplyOrganizationSnapshot(employee);
        entity.Source = source;
        entity.PunchType = punchType;

        _db.AttendancePunches.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        await RecalculateAsync(employee, request.PunchTime.Date, source, cancellationToken);
        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        AttendancePunchRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendancePunches
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendancePunch), id);

        if (request.PunchTime == default)
        {
            throw new ValidationAppException("Enter the punch time.");
        }

        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");

        var punchType = DailyAttendanceMappings.TryCanonicalPunchType(request.PunchType, out var canonicalPunch)
            ? canonicalPunch
            : "CheckIn";

        if (request.DeviceId.HasValue &&
            !await _db.AttendanceDevices.AnyAsync(x => x.Id == request.DeviceId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected device no longer exists.");
        }

        if (request.LocationId.HasValue &&
            !await _db.AttendanceLocations.AnyAsync(x => x.Id == request.LocationId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected location no longer exists.");
        }

        if (await _db.AttendancePunches.AnyAsync(
                x => x.Id != id && x.EmployeeId == employee.Id &&
                     x.PunchTime == request.PunchTime && x.PunchType == punchType,
                cancellationToken))
        {
            throw new ValidationAppException("A matching punch already exists for this employee.");
        }

        var oldEmployeeId = entity.EmployeeId;
        var oldDate = entity.PunchTime.Date;
        var newDate = request.PunchTime.Date;

        entity.Apply(request);
        entity.ApplyOrganizationSnapshot(employee);
        entity.PunchType = punchType;
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);

        await RecalculateAsync(employee, newDate, entity.Source, cancellationToken);

        if (oldEmployeeId != employee.Id)
        {
            var oldEmployee = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == oldEmployeeId, cancellationToken);
            if (oldEmployee is not null)
            {
                await RecalculateAsync(oldEmployee, oldDate, entity.Source, cancellationToken);
            }
        }
        else if (newDate != oldDate)
        {
            await RecalculateAsync(employee, oldDate, entity.Source, cancellationToken);
        }
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendancePunches
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendancePunch), id);

        var date = entity.PunchTime.Date;
        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == entity.EmployeeId, cancellationToken);

        _db.AttendancePunches.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);

        if (employee is not null)
        {
            await RecalculateAsync(employee, date, AttendanceSourceValues.Manual, cancellationToken);
        }
    }

    private async Task RecalculateAsync(
        Employee employee,
        DateTime date,
        string source,
        CancellationToken cancellationToken)
    {
        var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
        await AttendanceRecordSync.SyncFromPunchesAsync(
            _db,
            _currentUser.TenantId ?? Guid.Empty,
            _currentUser.UserId,
            _clock.UtcNow,
            employee,
            date.Date,
            catalog,
            overwriteExisting: true,
            source,
            cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
