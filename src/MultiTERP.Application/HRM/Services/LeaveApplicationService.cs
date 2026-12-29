using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveApplicationService : ILeaveApplicationService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveApplicationService(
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
        DateTime? fromDate,
        DateTime? toDate,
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

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            query = query.Where(x => x.ToDate >= from);
        }

        if (toDate.HasValue)
        {
            var to = toDate.Value.Date;
            query = query.Where(x => x.FromDate <= to);
        }

        query = OrganizationScopeFilter.Apply(
            query,
            branchIds,
            departmentIds,
            sectionIds,
            OrganizationScopeFilter.Combine(employeeId, employeeIds));

        var rows = await query
            .OrderByDescending(x => x.CreationTime)
            .ThenByDescending(x => x.FromDate)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<LeaveApplicationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await BaseQuery().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entity?.ToDto();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);

    public async Task<LeaveApplicationBalancePreviewDto> GetBalancePreviewAsync(
        Guid employeeId,
        Guid leaveTypeId,
        DateTime? fromDate,
        CancellationToken cancellationToken = default)
    {
        if (employeeId == Guid.Empty || leaveTypeId == Guid.Empty)
        {
            throw new ValidationAppException("Select an employee and leave type to preview the leave balance.");
        }

        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == employeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");

        _ = await _db.LeaveTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == leaveTypeId, cancellationToken)
            ?? throw new ValidationAppException("The selected leave type no longer exists.");

        var leaveYear = (fromDate ?? _clock.UtcNow.Date).Year;
        var snapshot = await LeaveBalanceCalculator.GetSnapshotAsync(
            _db,
            employeeId,
            leaveTypeId,
            leaveYear,
            cancellationToken);

        var policies = await _db.LeavePolicies
            .AsNoTracking()
            .Where(x => x.LeaveTypeId == leaveTypeId && x.IsActive)
            .ToListAsync(cancellationToken);
        var applicablePolicies = policies
            .Where(x => LeavePolicyResolver.IsApplicable(x, employee))
            .ToList();
        var policy = LeavePolicyResolver.Resolve(
            leaveTypeId,
            LeavePolicyResolver.YearAnchor(leaveYear),
            applicablePolicies);
        var yearSetting = await _db.LeaveYearSettings
            .AsNoTracking()
            .Where(x => x.Year == leaveYear)
            .OrderByDescending(x => x.IsCurrent)
            .FirstOrDefaultAsync(cancellationToken);

        return new LeaveApplicationBalancePreviewDto(
            leaveYear,
            snapshot.EntitlementDays,
            snapshot.OpeningDays,
            snapshot.AdjustmentDays,
            snapshot.AvailedDays,
            snapshot.RemainingDays,
            policy?.Name,
            yearSetting?.IsClosed ?? false);
    }

    public async Task<LeaveApplicationDto> CreateAsync(
        LeaveApplicationRequest request,
        CancellationToken cancellationToken = default)
    {
        var prepared = await PrepareAsync(request, null, cancellationToken);

        var now = _clock.UtcNow;
        var entity = new LeaveApplication
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            Status = LeaveStatusValues.Pending,
            CurrentApprovalLevel = 0,
            RequiredApprovalLevels = prepared.RequiredApprovalLevels,
            LeavePolicyId = prepared.Policy?.Id,
            EmployeeId = request.EmployeeId,
            LeaveTypeId = request.LeaveTypeId,
            FromDate = request.FromDate.Date,
            ToDate = request.ToDate.Date,
            IsHalfDay = request.IsHalfDay,
            HalfDaySession = prepared.HalfDaySession,
            TotalDays = prepared.TotalDays,
            Reason = request.Reason.Trim(),
            SupportingDocumentName = string.IsNullOrWhiteSpace(request.SupportingDocumentName)
                ? null
                : request.SupportingDocumentName.Trim(),
            SupportingDocumentPath = string.IsNullOrWhiteSpace(request.SupportingDocumentPath)
                ? null
                : request.SupportingDocumentPath.Trim(),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.LeaveApplications.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        LeaveApplicationRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveApplication), id);

        if (!string.Equals(entity.Status, LeaveStatusValues.Pending, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending leave applications can be updated.");
        }

        if (entity.CurrentApprovalLevel > 0)
        {
            throw new ValidationAppException("This leave application is already in the approval workflow and cannot be edited.");
        }

        if (string.IsNullOrWhiteSpace(request.SupportingDocumentPath) &&
            !string.IsNullOrWhiteSpace(entity.SupportingDocumentPath))
        {
            request.SupportingDocumentPath = entity.SupportingDocumentPath;
            request.SupportingDocumentName = entity.SupportingDocumentName;
        }

        var prepared = await PrepareAsync(request, id, cancellationToken);
        entity.EmployeeId = request.EmployeeId;
        entity.LeaveTypeId = request.LeaveTypeId;
        entity.LeavePolicyId = prepared.Policy?.Id;
        entity.RequiredApprovalLevels = prepared.RequiredApprovalLevels;
        entity.FromDate = request.FromDate.Date;
        entity.ToDate = request.ToDate.Date;
        entity.IsHalfDay = request.IsHalfDay;
        entity.HalfDaySession = prepared.HalfDaySession;
        entity.TotalDays = prepared.TotalDays;
        entity.Reason = request.Reason.Trim();

        if (!string.IsNullOrWhiteSpace(request.SupportingDocumentPath))
        {
            entity.SupportingDocumentPath = request.SupportingDocumentPath.Trim();
            entity.SupportingDocumentName = string.IsNullOrWhiteSpace(request.SupportingDocumentName)
                ? null
                : request.SupportingDocumentName.Trim();
        }
        entity.ApplyOrganizationScope(request);

        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveApplication), id);

        if (entity.Status is not (LeaveStatusValues.Pending or LeaveStatusValues.Approved))
        {
            throw new ValidationAppException("Only pending or approved leave applications can be cancelled.");
        }

        entity.Status = LeaveStatusValues.Cancelled;
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveApplication), id);

        if (!string.Equals(entity.Status, LeaveStatusValues.Pending, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending leave applications can be deleted.");
        }

        _db.LeaveApplications.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<(LeavePolicy? Policy, decimal TotalDays, int RequiredApprovalLevels, string? HalfDaySession)> PrepareAsync(
        LeaveApplicationRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (request.ToDate.Date < request.FromDate.Date)
        {
            throw new ValidationAppException("The leave to date cannot be before the from date.");
        }

        if (request.IsHalfDay && request.ToDate.Date != request.FromDate.Date)
        {
            throw new ValidationAppException("A half-day leave must start and end on the same date.");
        }

        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");

        var leaveType = await _db.LeaveTypes.FirstOrDefaultAsync(x => x.Id == request.LeaveTypeId, cancellationToken)
            ?? throw new ValidationAppException("The selected leave type no longer exists.");

        var policies = await _db.LeavePolicies
            .AsNoTracking()
            .Where(x => x.LeaveTypeId == request.LeaveTypeId && x.IsActive)
            .ToListAsync(cancellationToken);
        var applicablePolicies = policies
            .Where(x => LeavePolicyResolver.IsApplicable(x, employee))
            .ToList();

        LeavePolicy? policy;
        if (request.LeavePolicyId.HasValue && request.LeavePolicyId.Value != Guid.Empty)
        {
            policy = applicablePolicies.FirstOrDefault(x => x.Id == request.LeavePolicyId.Value);
            if (policy is null)
            {
                throw new ValidationAppException("The selected leave policy is not valid for this leave type.");
            }
        }
        else
        {
            policy = LeavePolicyResolver.Resolve(request.LeaveTypeId, request.FromDate, applicablePolicies);
        }

        if (request.IsHalfDay && (!leaveType.AllowsHalfDay || (policy is not null && !policy.AllowsHalfDay)))
        {
            throw new ValidationAppException("Half-day leave is not allowed for the selected leave type or policy.");
        }

        var requiresDocument = leaveType.RequiresDocument || (policy?.RequiresDocument ?? false);
        if (requiresDocument && string.IsNullOrWhiteSpace(request.SupportingDocumentName))
        {
            throw new ValidationAppException("A supporting document is required for this leave type.");
        }

        var totalDays = request.IsHalfDay
            ? 0.5m
            : (request.ToDate.Date - request.FromDate.Date).Days + 1m;

        if (policy is not null && policy.MaxConsecutiveDays > 0 && totalDays > policy.MaxConsecutiveDays)
        {
            throw new ValidationAppException(
                $"This leave policy allows at most {policy.MaxConsecutiveDays} consecutive day(s) per application.");
        }

        var overlapping = await _db.LeaveApplications.AnyAsync(
            x => (excludeId == null || x.Id != excludeId.Value) &&
                 x.EmployeeId == request.EmployeeId &&
                 x.Status != LeaveStatusValues.Rejected &&
                 x.Status != LeaveStatusValues.Cancelled &&
                 x.FromDate <= request.ToDate.Date &&
                 x.ToDate >= request.FromDate.Date,
            cancellationToken);

        if (overlapping)
        {
            throw new ValidationAppException("An overlapping leave application already exists for these dates.");
        }

        var leaveYear = request.FromDate.Year;
        var remaining = await LeaveBalanceCalculator.GetRemainingAsync(
            _db,
            request.EmployeeId,
            request.LeaveTypeId,
            leaveYear,
            cancellationToken);

        if (remaining < totalDays)
        {
            throw new ValidationAppException(
                $"Insufficient leave balance: {remaining:0.##} day(s) available, {totalDays:0.##} day(s) requested.");
        }

        var halfDaySession = request.IsHalfDay
            ? LeaveHalfDaySessionValues.CanonicalOr(request.HalfDaySession, LeaveHalfDaySessionValues.FirstHalf)
            : null;

        return (policy, totalDays, policy?.ApprovalLevels ?? 1, halfDaySession);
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
