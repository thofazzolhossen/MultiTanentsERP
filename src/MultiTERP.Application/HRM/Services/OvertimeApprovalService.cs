using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class OvertimeApprovalService : IOvertimeApprovalService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public OvertimeApprovalService(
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

        if (!string.IsNullOrWhiteSpace(status) &&
            !string.Equals(status.Trim(), "All", StringComparison.OrdinalIgnoreCase))
        {
            var canonical = CanonicalRequestStatus(status);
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

    public Task<OvertimeRequestDto> ApproveAsync(
        Guid id,
        AttendanceDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(id, request, approve: true, cancellationToken);

    public Task<OvertimeRequestDto> RejectAsync(
        Guid id,
        AttendanceDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(id, request, approve: false, cancellationToken);

    private async Task<OvertimeRequestDto> DecideAsync(
        Guid id,
        AttendanceDecisionRequest decision,
        bool approve,
        CancellationToken cancellationToken)
    {
        var request = await _db.OvertimeRequests
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(OvertimeRequest), id);

        if (!string.Equals(request.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("This overtime request has already been processed.");
        }

        var now = _clock.UtcNow;
        var remarks = string.IsNullOrWhiteSpace(decision.Remarks) ? null : decision.Remarks.Trim();
        if (remarks is { Length: > 1000 })
        {
            remarks = remarks[..1000];
        }

        if (approve)
        {
            if (!await _db.Employees.AnyAsync(e => e.Id == request.EmployeeId, cancellationToken))
            {
                throw new ValidationAppException("The employee for this request no longer exists.");
            }

            var date = request.OvertimeDate.Date;
            if (await _db.OvertimeEntries.AnyAsync(
                    x => x.EmployeeId == request.EmployeeId && x.OvertimeDate == date,
                    cancellationToken))
            {
                throw new ValidationAppException(
                    $"An overtime entry already exists for this employee on {date:yyyy-MM-dd}.");
            }

            var entry = new OvertimeEntry
            {
                TenantId = request.TenantId,
                EmployeeId = request.EmployeeId,
                OvertimeDate = date,
                OvertimeType = request.OvertimeType,
                Minutes = request.RequestedMinutes,
                Source = "Request",
                RequestId = request.Id,
                Remarks = request.Reason.Length > 1000 ? request.Reason[..1000] : request.Reason,
                CreationTime = now,
                CreatorId = _currentUser.UserId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N"),
                BranchId = request.BranchId,
                DepartmentId = request.DepartmentId,
                SectionId = request.SectionId
            };
            _db.OvertimeEntries.Add(entry);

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
