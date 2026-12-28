using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveApprovalService : ILeaveApprovalService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveApprovalService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = BaseQuery();

        if (!string.IsNullOrWhiteSpace(status) &&
            !string.Equals(status.Trim(), "All", StringComparison.OrdinalIgnoreCase) &&
            LeaveStatusValues.TryCanonicalize(status, out var canonicalStatus))
        {
            query = query.Where(x => x.Status == canonicalStatus);
        }

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        }

        if (leaveTypeId.HasValue && leaveTypeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.LeaveTypeId == leaveTypeId.Value);
        }

        query = OrganizationScopeFilter.Apply(
            query,
            branchIds,
            departmentIds,
            sectionIds,
            OrganizationScopeFilter.Combine(employeeId, employeeIds));

        var rows = await query
            .OrderBy(x => x.Status == LeaveStatusValues.Pending ? 0 : 1)
            .ThenByDescending(x => x.FromDate)
            .ThenBy(x => x.EmployeeId)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);

    public Task<LeaveApplicationDto> ApproveAsync(
        Guid id,
        AttendanceDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(id, request, approve: true, cancellationToken);

    public Task<LeaveApplicationDto> RejectAsync(
        Guid id,
        AttendanceDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(id, request, approve: false, cancellationToken);

    private async Task<LeaveApplicationDto> DecideAsync(
        Guid id,
        AttendanceDecisionRequest decision,
        bool approve,
        CancellationToken cancellationToken)
    {
        var application = await _db.LeaveApplications
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveApplication), id);

        if (!string.Equals(application.Status, LeaveStatusValues.Pending, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("This leave application has already been processed.");
        }

        var now = _clock.UtcNow;
        var remarks = string.IsNullOrWhiteSpace(decision.Remarks) ? null : decision.Remarks.Trim();
        if (remarks is { Length: > 1000 })
        {
            remarks = remarks[..1000];
        }

        var level = application.CurrentApprovalLevel + 1;
        var requiredLevels = Math.Max(application.RequiredApprovalLevels, 1);

        _db.LeaveApprovals.Add(new LeaveApproval
        {
            TenantId = application.TenantId,
            LeaveApplicationId = application.Id,
            Level = level,
            ApproverUserId = _currentUser.UserId,
            Decision = approve ? "Approved" : "Rejected",
            Remarks = remarks,
            DecidedAt = now,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        });

        application.CurrentApprovalLevel = level;
        application.LastModificationTime = now;
        application.LastModifierId = _currentUser.UserId;
        application.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        if (!approve)
        {
            application.Status = LeaveStatusValues.Rejected;
            application.ApprovedBy = _currentUser.UserId;
            application.ApprovedAt = now;
            application.ApproverRemarks = remarks;
        }
        else if (level >= requiredLevels)
        {
            application.Status = LeaveStatusValues.Approved;
            application.ApprovedBy = _currentUser.UserId;
            application.ApprovedAt = now;
            application.ApproverRemarks = remarks;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (await BaseQuery().FirstAsync(x => x.Id == id, cancellationToken)).ToDto();
    }

    private IQueryable<LeaveApplication> BaseQuery() =>
        _db.LeaveApplications
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.LeaveType)
            .Include(x => x.LeavePolicy)
            .Include(x => x.Approvals);
}
