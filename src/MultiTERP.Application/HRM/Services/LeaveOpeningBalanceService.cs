using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveOpeningBalanceService : ILeaveOpeningBalanceService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveOpeningBalanceService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveOpeningBalanceDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.LeaveOpeningBalances
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.LeaveType)
            .AsQueryable();

        if (leaveYear.HasValue)
        {
            query = query.Where(x => x.LeaveYear == leaveYear.Value);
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
            .OrderByDescending(x => x.LeaveYear)
            .ThenBy(x => x.Employee!.EmployeeNo)
            .ThenBy(x => x.LeaveType!.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken);

    public async Task<LeaveOpeningBalanceDto> CreateAsync(
        LeaveOpeningBalanceRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureValidAsync(request, null, cancellationToken);

        var now = _clock.UtcNow;
        var entity = new LeaveOpeningBalance
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = request.EmployeeId,
            LeaveTypeId = request.LeaveTypeId,
            LeaveYear = request.LeaveYear,
            OpeningDays = request.OpeningDays,
            Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim(),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.LeaveOpeningBalances.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LeaveOpeningBalanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveOpeningBalances.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveOpeningBalance), id);

        await EnsureValidAsync(request, id, cancellationToken);

        entity.EmployeeId = request.EmployeeId;
        entity.LeaveTypeId = request.LeaveTypeId;
        entity.LeaveYear = request.LeaveYear;
        entity.OpeningDays = request.OpeningDays;
        entity.Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();
        entity.ApplyOrganizationScope(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveOpeningBalances.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveOpeningBalance), id);

        _db.LeaveOpeningBalances.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureValidAsync(
        LeaveOpeningBalanceRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (!await _db.Employees.AnyAsync(x => x.Id == request.EmployeeId, cancellationToken))
        {
            throw new ValidationAppException("The selected employee no longer exists.");
        }

        if (!await _db.LeaveTypes.AnyAsync(x => x.Id == request.LeaveTypeId, cancellationToken))
        {
            throw new ValidationAppException("The selected leave type no longer exists.");
        }

        if (await _db.LeaveOpeningBalances.AnyAsync(
                x => (excludeId == null || x.Id != excludeId.Value) &&
                     x.EmployeeId == request.EmployeeId &&
                     x.LeaveTypeId == request.LeaveTypeId &&
                     x.LeaveYear == request.LeaveYear,
                cancellationToken))
        {
            throw new ValidationAppException(
                $"An opening balance already exists for this employee, leave type and year {request.LeaveYear}.");
        }
    }

    private async Task<LeaveOpeningBalance> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.LeaveOpeningBalances
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.LeaveType)
            .FirstAsync(x => x.Id == id, cancellationToken);
}
