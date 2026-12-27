using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class AttendanceRecordService :
    IDailyAttendanceService,
    IManualAttendanceService,
    IAttendanceCorrectionService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public AttendanceRecordService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<AttendanceRecordDto>> GetAllAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? employeeId = null,
        string? status = null,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.AttendanceRecords
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(e => e!.Department)
            .Include(x => x.Employee)
            .ThenInclude(e => e!.Branch)
            .Include(x => x.Employee)
            .ThenInclude(e => e!.Section)
            .Include(x => x.Branch)
            .Include(x => x.Department)
            .Include(x => x.Section)
            .AsQueryable();

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            query = query.Where(x => x.AttendanceDate >= from);
        }

        if (toDate.HasValue)
        {
            var to = toDate.Value.Date;
            query = query.Where(x => x.AttendanceDate <= to);
        }

        var employeeFilterIds = AttendanceOrgFilter.CleanIds(employeeIds);
        if (employeeFilterIds.Length == 0 &&
            employeeId.HasValue &&
            employeeId.Value != Guid.Empty)
        {
            employeeFilterIds = [employeeId.Value];
        }

        query = AttendanceOrgFilter.Apply(
            query,
            employeeFilterIds,
            AttendanceOrgFilter.CleanIds(branchIds),
            AttendanceOrgFilter.CleanIds(departmentIds),
            AttendanceOrgFilter.CleanIds(sectionIds));

        if (!string.IsNullOrWhiteSpace(status) &&
            AttendanceStatusValues.TryCanonicalize(status, out var canonicalStatus))
        {
            query = query.Where(x => x.Status == canonicalStatus);
        }

        var rows = await query
            .OrderByDescending(x => x.AttendanceDate)
            .ThenBy(x => x.EmployeeId)
            .ToListAsync(cancellationToken);

        var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
        return rows.Select(x => x.ToDto(catalog)).ToList();
    }

    public async Task<AttendanceRecordDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceRecords
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(e => e!.Department)
            .Include(x => x.Employee)
            .ThenInclude(e => e!.Branch)
            .Include(x => x.Employee)
            .ThenInclude(e => e!.Section)
            .Include(x => x.Branch)
            .Include(x => x.Department)
            .Include(x => x.Section)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity is null)
        {
            return null;
        }

        var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
        return entity.ToDto(catalog);
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<AttendanceShiftPreviewDto> ResolveShiftAsync(
        Guid employeeId,
        DateTime date,
        CancellationToken cancellationToken = default)
    {
        var day = date.Date;
        if (day == default)
        {
            throw new ValidationAppException("Select the attendance date.");
        }

        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");

        var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
        var timing = await AttendanceTimingResolver.ResolveForEmployeeAsync(
            _db, employee, day, catalog, cancellationToken);

        return new AttendanceShiftPreviewDto(
            timing.ShiftId,
            timing.ShiftName,
            timing.ShiftCode,
            timing.ShiftStartTime,
            timing.ShiftEndTime,
            timing.ShiftStart,
            timing.ShiftEnd,
            timing.TimingSource);
    }

    public async Task<AttendanceRecordDto> CreateAsync(
        AttendanceRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        var date = request.AttendanceDate.Date;
        if (date == default)
        {
            throw new ValidationAppException("Select the attendance date.");
        }

        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");

        EnsureValidTimes(request.CheckInTime, request.CheckOutTime);

        if (await _db.AttendanceRecords.AnyAsync(
                x => x.EmployeeId == request.EmployeeId && x.AttendanceDate == date,
                cancellationToken))
        {
            throw new ValidationAppException(
                $"Attendance for {employee.EmployeeNo} on {date:yyyy-MM-dd} already exists.");
        }

        var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
        var timing = await AttendanceTimingResolver.ResolveForEmployeeAsync(
            _db, employee, date, catalog, cancellationToken);
        var evaluation = AttendanceCalculationEngine.EvaluateTimes(
            date, request.CheckInTime, request.CheckOutTime, timing);

        var now = _clock.UtcNow;
        var entity = new AttendanceRecord
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyRequest(request);
        entity.ApplyOrganizationSnapshot(employee);
        entity.ApplyShiftSnapshot(timing);
        entity.WorkMinutes = evaluation.WorkMinutes;
        entity.OvertimeMinutes = evaluation.OvertimeMinutes;
        entity.IsLate = evaluation.IsLate;
        entity.IsEarlyOut = evaluation.IsEarlyOut;

        _db.AttendanceRecords.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        AttendanceRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceRecords
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRecord), id);

        var date = request.AttendanceDate.Date;
        if (date == default)
        {
            throw new ValidationAppException("Select the attendance date.");
        }

        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");

        EnsureValidTimes(request.CheckInTime, request.CheckOutTime);

        if (await _db.AttendanceRecords.AnyAsync(
                x => x.EmployeeId == request.EmployeeId && x.AttendanceDate == date && x.Id != id,
                cancellationToken))
        {
            throw new ValidationAppException(
                $"Attendance for this employee on {date:yyyy-MM-dd} already exists.");
        }

        var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
        var timing = await AttendanceTimingResolver.ResolveForEmployeeAsync(
            _db, employee, date, catalog, cancellationToken);
        var evaluation = AttendanceCalculationEngine.EvaluateTimes(
            date, request.CheckInTime, request.CheckOutTime, timing);

        var previousEmployeeId = entity.EmployeeId;
        entity.ApplyRequest(request);
        entity.ApplyOrganizationSnapshot(employee, overwrite: previousEmployeeId != request.EmployeeId);
        entity.ApplyShiftSnapshot(timing);
        entity.WorkMinutes = evaluation.WorkMinutes;
        entity.OvertimeMinutes = evaluation.OvertimeMinutes;
        entity.IsLate = evaluation.IsLate;
        entity.IsEarlyOut = evaluation.IsEarlyOut;
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceRecords
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRecord), id);

        _db.AttendanceRecords.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<AttendanceRecordDto> CorrectAsync(
        Guid id,
        AttendanceCorrectionRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.AttendanceRecords
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRecord), id);

        EnsureValidTimes(request.CheckInTime, request.CheckOutTime);

        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == entity.EmployeeId, cancellationToken);
        var date = entity.AttendanceDate.Date;
        if (employee is not null)
        {
            var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
            var timing = await AttendanceTimingResolver.ResolveForEmployeeAsync(
                _db, employee, date, catalog, cancellationToken);
            var evaluation = AttendanceCalculationEngine.EvaluateTimes(
                date, request.CheckInTime, request.CheckOutTime, timing);

            entity.ApplyOrganizationSnapshot(employee, overwrite: false);
            entity.ApplyShiftSnapshot(timing);
            entity.WorkMinutes = evaluation.WorkMinutes;
            entity.OvertimeMinutes = evaluation.OvertimeMinutes;
            entity.IsLate = evaluation.IsLate;
            entity.IsEarlyOut = evaluation.IsEarlyOut;
        }

        entity.ApplyCorrection(request);
        entity.Source = AttendanceSourceValues.Correction;
        entity.IsCorrected = true;
        entity.CorrectionReason = request.CorrectionReason.Trim();
        entity.CorrectedBy = _currentUser.UserId;
        entity.CorrectedAt = _clock.UtcNow;
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
        return (await GetAsync(id, cancellationToken))!;
    }

    private static void EnsureValidTimes(DateTime? checkIn, DateTime? checkOut)
    {
        if (checkIn.HasValue && checkOut.HasValue && checkOut.Value <= checkIn.Value)
        {
            throw new ValidationAppException("Check-out time must be after check-in time.");
        }
    }
}
