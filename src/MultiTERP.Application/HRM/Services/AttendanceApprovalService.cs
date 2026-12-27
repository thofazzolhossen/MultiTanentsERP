using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class AttendanceApprovalService : IAttendanceApprovalService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public AttendanceApprovalService(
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
            var canonical = AttendanceRegularizationService.CanonicalRequestStatus(status);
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

    public Task<AttendanceRegularizationDto> ApproveAsync(
        Guid id,
        AttendanceDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(id, request, approve: true, cancellationToken);

    public Task<AttendanceRegularizationDto> RejectAsync(
        Guid id,
        AttendanceDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(id, request, approve: false, cancellationToken);

    private async Task<AttendanceRegularizationDto> DecideAsync(
        Guid id,
        AttendanceDecisionRequest decision,
        bool approve,
        CancellationToken cancellationToken)
    {
        var request = await _db.AttendanceRegularizations
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRegularization), id);

        if (!string.Equals(request.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("This regularization request has already been processed.");
        }

        var now = _clock.UtcNow;
        var remarks = string.IsNullOrWhiteSpace(decision.Remarks) ? null : decision.Remarks.Trim();
        if (remarks is { Length: > 1000 })
        {
            remarks = remarks[..1000];
        }

        if (approve)
        {
            if (request.RequestedCheckIn.HasValue &&
                request.RequestedCheckOut.HasValue &&
                request.RequestedCheckOut.Value <= request.RequestedCheckIn.Value)
            {
                throw new ValidationAppException(
                    "Requested check-out time must be after requested check-in time.");
            }

            var employee = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken)
                ?? throw new ValidationAppException("The employee for this request no longer exists.");

            var date = request.AttendanceDate.Date;
            var record = await _db.AttendanceRecords
                .FirstOrDefaultAsync(
                    x => x.EmployeeId == request.EmployeeId && x.AttendanceDate == date,
                    cancellationToken);

            var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
            var timing = await AttendanceTimingResolver.ResolveForEmployeeAsync(
                _db, employee, date, catalog, cancellationToken);
            var evaluation = AttendanceCalculationEngine.EvaluateTimes(
                date, request.RequestedCheckIn, request.RequestedCheckOut, timing);

            if (record is null)
            {
                record = new AttendanceRecord
                {
                    TenantId = request.TenantId,
                    EmployeeId = request.EmployeeId,
                    AttendanceDate = date,
                    CreationTime = now,
                    CreatorId = _currentUser.UserId,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                };
                _db.AttendanceRecords.Add(record);
                record.ApplyOrganizationSnapshot(employee);
            }
            else
            {
                record.ApplyOrganizationSnapshot(employee, overwrite: false);
                record.LastModificationTime = now;
                record.LastModifierId = _currentUser.UserId;
                record.ConcurrencyStamp = Guid.NewGuid().ToString("N");
            }

            record.CheckInTime = request.RequestedCheckIn;
            record.CheckOutTime = request.RequestedCheckOut;
            record.Status = AttendanceStatusValues.CanonicalOr(
                request.RequestedStatus,
                AttendanceStatusValues.Present);
            record.WorkMinutes = evaluation.WorkMinutes;
            record.OvertimeMinutes = evaluation.OvertimeMinutes;
            record.IsLate = evaluation.IsLate;
            record.IsEarlyOut = evaluation.IsEarlyOut;
            record.Source = AttendanceSourceValues.Regularization;
            record.ApplyShiftSnapshot(timing);
            record.IsCorrected = true;
            record.CorrectionReason = BuildCorrectionReason(request.Reason);
            record.CorrectedBy = _currentUser.UserId;
            record.CorrectedAt = now;
            request.Status = "Approved";
        }
        else
        {
            request.Status = "Rejected";
        }

        request.ApprovedBy = _currentUser.UserId;
        request.ApprovedAt = now;
        request.ApproverRemarks = remarks;
        request.LastModificationTime = now;
        request.LastModifierId = _currentUser.UserId;
        request.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
        return (await GetAsync(id, cancellationToken))!;
    }

    private static string BuildCorrectionReason(string? reason)
    {
        const string prefix = "Regularization approved: ";
        const int maxLength = 1000;

        var text = (reason ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            return prefix.TrimEnd();
        }

        var available = maxLength - prefix.Length;
        if (text.Length > available)
        {
            text = text[..available];
        }

        return prefix + text;
    }
}
