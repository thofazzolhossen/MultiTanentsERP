using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeavePendingApplicationService : ILeavePendingApplicationService
{
    private readonly IApplicationDbContext _db;

    public LeavePendingApplicationService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = BaseQuery().Where(x => x.Status == LeaveStatusValues.Pending);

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
            .OrderByDescending(x => x.FromDate)
            .ThenBy(x => x.EmployeeId)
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

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveApplication), id);

        if (!string.Equals(entity.Status, LeaveStatusValues.Pending, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending leave applications can be withdrawn from this page.");
        }

        _db.LeaveApplications.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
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
