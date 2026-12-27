using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

/// <summary>
/// Converts punch machine data into Present attendance records. Dates that already
/// contain a Present attendance record are skipped so repeated processing never
/// creates duplicates or overwrites an existing Present row.
/// </summary>
public sealed class PunchMachineAttendanceService : IPunchMachineAttendanceService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public PunchMachineAttendanceService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<IReadOnlyList<PunchMachineAttendanceRowDto>> GetCandidatesAsync(
        DateTime? fromDate,
        DateTime? toDate,
        Guid? employeeId,
        Guid? deviceId,
        CancellationToken cancellationToken = default)
    {
        var (from, to) = NormalizePreviewRange(fromDate, toDate);

        var query = _db.AttendancePunches
            .AsNoTracking()
            .Include(p => p.Employee)
            .ThenInclude(e => e!.Department)
            .Include(p => p.Device)
            .Where(p => p.PunchTime >= from && p.PunchTime < to.AddDays(1));

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            query = query.Where(p => p.EmployeeId == employeeId.Value);
        }

        if (deviceId.HasValue && deviceId.Value != Guid.Empty)
        {
            query = query.Where(p => p.DeviceId == deviceId.Value);
        }

        var punches = await query
            .OrderBy(p => p.PunchTime)
            .ToListAsync(cancellationToken);

        if (punches.Count == 0)
        {
            return [];
        }

        var employeeIds = punches.Select(p => p.EmployeeId).Distinct().ToList();
        var records = await _db.AttendanceRecords
            .AsNoTracking()
            .Where(r => employeeIds.Contains(r.EmployeeId) &&
                        r.AttendanceDate >= from &&
                        r.AttendanceDate < to.AddDays(1))
            .ToListAsync(cancellationToken);
        var recordByKey = records
            .GroupBy(r => (r.EmployeeId, r.AttendanceDate.Date))
            .ToDictionary(g => g.Key, g => g.First());

        var rows = new List<PunchMachineAttendanceRowDto>();
        foreach (var group in punches.GroupBy(p => (p.EmployeeId, p.PunchTime.Date)))
        {
            var ordered = group.OrderBy(p => p.PunchTime).ToList();
            var first = ordered[0];
            var employee = first.Employee;
            recordByKey.TryGetValue(group.Key, out var record);
            var alreadyPresent = record is not null &&
                string.Equals(record.Status, AttendanceStatusValues.Present, StringComparison.OrdinalIgnoreCase);
            var action = record is null
                ? "Insert Present"
                : alreadyPresent
                    ? "Skip (already present)"
                    : "Update to Present";
            var deviceNames = ordered
                .Select(p => p.Device?.Name)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            rows.Add(new PunchMachineAttendanceRowDto(
                group.Key.EmployeeId,
                employee?.EmployeeNo ?? string.Empty,
                DailyAttendanceMappings.EmployeeFullName(employee),
                employee?.Department?.Name,
                group.Key.Item2,
                first.PunchTime,
                ordered.Count > 1 ? ordered[^1].PunchTime : null,
                ordered.Count,
                deviceNames.Count > 0 ? string.Join(", ", deviceNames) : null,
                record?.Status,
                record?.Source,
                alreadyPresent,
                action));
        }

        return rows
            .OrderByDescending(r => r.AttendanceDate)
            .ThenBy(r => r.EmployeeNo)
            .ToList();
    }

    public async Task<PunchMachineAttendanceResultDto> ProcessAsync(
        PunchMachineAttendanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var today = _clock.UtcNow.Date;
        var from = (request.FromDate ?? today).Date;
        var to = (request.ToDate ?? from).Date;

        if (from == default || to == default)
        {
            throw new ValidationAppException("Select the from and to dates.");
        }

        if (to < from)
        {
            throw new ValidationAppException("The to date cannot be before the from date.");
        }

        if ((to - from).TotalDays > 366)
        {
            throw new ValidationAppException("Process at most 366 days at a time.");
        }

        var now = _clock.UtcNow;
        var tenantId = _currentUser.TenantId ?? Guid.Empty;
        var actorId = _currentUser.UserId;
        var employees = await _db.Employees.AsNoTracking().ToListAsync(cancellationToken);
        var mappings = await _db.EmployeeBiometricMappings.AsNoTracking().ToListAsync(cancellationToken);
        var employeesById = employees.ToDictionary(e => e.Id);
        var employeesByNo = AttendanceDeviceLogMatching.BuildByEmployeeNo(employees);
        var employeesByBiometric = AttendanceDeviceLogMatching.BuildByBiometricId(mappings, employeesById);

        var logsProcessed = 0;
        var logsSkipped = 0;
        var logsFailed = 0;

        if (request.ProcessPendingLogs)
        {
            var logQuery = _db.AttendanceDeviceLogs
                .Where(x => !x.IsProcessed &&
                            (x.ProcessStatus == "Pending" || x.ProcessStatus == "Failed"));

            if (request.DeviceId.HasValue && request.DeviceId.Value != Guid.Empty)
            {
                logQuery = logQuery.Where(x => x.DeviceId == request.DeviceId.Value);
            }

            logQuery = logQuery.Where(x => x.PunchTime >= from && x.PunchTime < to.AddDays(1));
            var logs = await logQuery
                .OrderBy(x => x.PunchTime)
                .ToListAsync(cancellationToken);

            var addedPunches = new HashSet<(Guid EmployeeId, DateTime PunchTime, string PunchType)>();

            foreach (var log in logs)
            {
                var employee = AttendanceDeviceLogMatching.Resolve(
                    log, employeesById, employeesByNo, employeesByBiometric);

                if (employee is null)
                {
                    MarkLogFailed(log, "Employee could not be matched. Assign an employee or map the biometric ID, then retry.", now, actorId);
                    logsFailed++;
                    continue;
                }

                if (!DailyAttendanceMappings.TryCanonicalPunchType(log.PunchType, out var punchType))
                {
                    MarkLogFailed(log, "Punch type must be CheckIn or CheckOut.", now, actorId);
                    logsFailed++;
                    continue;
                }

                var key = (employee.Id, log.PunchTime, punchType);
                var duplicate = addedPunches.Contains(key) || await _db.AttendancePunches.AnyAsync(
                    x => x.EmployeeId == employee.Id &&
                         x.PunchTime == log.PunchTime &&
                         x.PunchType == punchType,
                    cancellationToken);

                if (duplicate)
                {
                    log.IsProcessed = true;
                    log.ProcessStatus = "Skipped";
                    log.ErrorMessage = "A matching punch already exists.";
                    log.ProcessedAt = now;
                    log.LastModificationTime = now;
                    log.LastModifierId = actorId;
                    log.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                    logsSkipped++;
                    continue;
                }

                addedPunches.Add(key);
                _db.AttendancePunches.Add(new AttendancePunch
                {
                    TenantId = tenantId,
                    EmployeeId = employee.Id,
                    BranchId = employee.BranchId,
                    DepartmentId = employee.DepartmentId,
                    SectionId = employee.SectionId,
                    PunchTime = log.PunchTime,
                    PunchType = punchType,
                    Source = AttendanceSourceValues.DeviceLog,
                    DeviceId = log.DeviceId,
                    Remarks = "Processed from device log.",
                    CreationTime = now,
                    CreatorId = actorId,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                });

                log.EmployeeId = employee.Id;
                log.EmployeeNo = employee.EmployeeNo;
                log.IsProcessed = true;
                log.ProcessStatus = "Processed";
                log.ProcessedAt = now;
                log.ErrorMessage = null;
                log.LastModificationTime = now;
                log.LastModifierId = actorId;
                log.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                logsProcessed++;
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        var punchQuery = _db.AttendancePunches
            .AsNoTracking()
            .Include(p => p.Employee)
            .ThenInclude(e => e!.Department)
            .Where(p => p.PunchTime >= from && p.PunchTime < to.AddDays(1));

        if (request.EmployeeId.HasValue && request.EmployeeId.Value != Guid.Empty)
        {
            punchQuery = punchQuery.Where(p => p.EmployeeId == request.EmployeeId.Value);
        }

        if (request.DeviceId.HasValue && request.DeviceId.Value != Guid.Empty)
        {
            punchQuery = punchQuery.Where(p => p.DeviceId == request.DeviceId.Value);
        }

        var punches = await punchQuery
            .OrderBy(p => p.PunchTime)
            .ToListAsync(cancellationToken);
        var punchesFound = punches.Count;

        if (punches.Count == 0)
        {
            var emptyMessage =
                $"Processed {logsProcessed} device log{(logsProcessed == 1 ? string.Empty : "s")}" +
                (logsFailed > 0 ? $", {logsFailed} failed" : string.Empty) +
                (logsSkipped > 0 ? $", {logsSkipped} skipped" : string.Empty) +
                ". No punch machine punches were found for the selected range.";
            return new PunchMachineAttendanceResultDto(
                logsProcessed, logsSkipped, logsFailed, 0, 0, 0, 0, emptyMessage);
        }

        var punchEmployeeIds = punches.Select(p => p.EmployeeId).Distinct().ToList();
        var existingRecords = await _db.AttendanceRecords
            .Where(r => punchEmployeeIds.Contains(r.EmployeeId) &&
                        r.AttendanceDate >= from &&
                        r.AttendanceDate < to.AddDays(1))
            .ToListAsync(cancellationToken);
        var recordByKey = existingRecords
            .GroupBy(r => (r.EmployeeId, r.AttendanceDate.Date))
            .ToDictionary(g => g.Key, g => g.First());

        var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
        var created = 0;
        var updated = 0;
        var skipped = 0;

        foreach (var group in punches.GroupBy(p => (p.EmployeeId, p.PunchTime.Date)))
        {
            var ordered = group.OrderBy(p => p.PunchTime).ToList();
            var employee = ordered[0].Employee;
            if (employee is null)
            {
                continue;
            }

            var date = group.Key.Item2;
            var key = (group.Key.EmployeeId, date);
            recordByKey.TryGetValue(key, out var record);

            if (record is not null &&
                string.Equals(record.Status, AttendanceStatusValues.Present, StringComparison.OrdinalIgnoreCase))
            {
                skipped++;
                continue;
            }

            var firstPunch = ordered[0].PunchTime;
            DateTime? lastPunch = ordered.Count > 1 ? ordered[^1].PunchTime : null;
            var timing = await AttendanceTimingResolver.ResolveForEmployeeAsync(
                _db, employee, date, catalog, cancellationToken);
            var evaluation = AttendanceCalculationEngine.EvaluateTimes(
                date, firstPunch, lastPunch, timing);
            var status = lastPunch.HasValue
                ? evaluation.DerivedStatus
                : AttendanceStatusValues.MissingCheckOut;

            if (record is null)
            {
                record = new AttendanceRecord
                {
                    TenantId = tenantId,
                    EmployeeId = employee.Id,
                    AttendanceDate = date,
                    CreationTime = now,
                    CreatorId = actorId,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                };
                _db.AttendanceRecords.Add(record);
                record.ApplyOrganizationSnapshot(employee);
                recordByKey[key] = record;
                created++;
            }
            else
            {
                record.ApplyOrganizationSnapshot(employee, overwrite: false);
                record.LastModificationTime = now;
                record.LastModifierId = actorId;
                record.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                updated++;
            }

            record.CheckInTime = firstPunch;
            record.CheckOutTime = lastPunch;
            record.Status = status;
            record.WorkMinutes = evaluation.WorkMinutes;
            record.OvertimeMinutes = evaluation.OvertimeMinutes;
            record.IsLate = evaluation.IsLate;
            record.IsEarlyOut = evaluation.IsEarlyOut;
            record.Source = AttendanceSourceValues.DeviceLog;
            record.Remarks = "Auto-marked from punch machine.";
            record.ApplyShiftSnapshot(timing);
        }

        await _db.SaveChangesAsync(cancellationToken);

        var message =
            $"Processed {logsProcessed} device log{(logsProcessed == 1 ? string.Empty : "s")}" +
            (logsFailed > 0 ? $", {logsFailed} failed" : string.Empty) +
            (logsSkipped > 0 ? $", {logsSkipped} skipped" : string.Empty) +
            $". {punchesFound} punch{(punchesFound == 1 ? string.Empty : "es")} found: " +
            $"{created} Present record{(created == 1 ? string.Empty : "s")} inserted, " +
            $"{updated} updated, {skipped} already present skipped.";

        return new PunchMachineAttendanceResultDto(
            logsProcessed, logsSkipped, logsFailed, punchesFound, created, updated, skipped, message);
    }

    private (DateTime From, DateTime To) NormalizePreviewRange(DateTime? fromDate, DateTime? toDate)
    {
        var today = _clock.UtcNow.Date;
        var from = (fromDate ?? today).Date;
        var to = (toDate ?? from).Date;
        if (to < from)
        {
            (from, to) = (to, from);
        }

        if (from == default)
        {
            from = today;
        }

        if (to == default)
        {
            to = from;
        }

        return (from, to);
    }

    private static void MarkLogFailed(AttendanceDeviceLog log, string error, DateTime now, Guid? actorId)
    {
        log.IsProcessed = false;
        log.ProcessStatus = "Failed";
        log.ErrorMessage = error;
        log.ProcessedAt = now;
        log.LastModificationTime = now;
        log.LastModifierId = actorId;
        log.ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }
}
