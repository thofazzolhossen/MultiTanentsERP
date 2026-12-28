using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveSupportingDocumentService : ILeaveSupportingDocumentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveSupportingDocumentService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveSupportingDocumentDto>> GetAllAsync(
        Guid? leaveApplicationId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.LeaveSupportingDocuments
            .AsNoTracking()
            .Include(x => x.LeaveApplication)
            .ThenInclude(x => x!.Employee)
            .Include(x => x.LeaveApplication)
            .ThenInclude(x => x!.LeaveType)
            .AsQueryable();

        if (leaveApplicationId.HasValue && leaveApplicationId.Value != Guid.Empty)
        {
            query = query.Where(x => x.LeaveApplicationId == leaveApplicationId.Value);
        }

        query = OrganizationScopeFilter.Apply(
            query,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds);

        var rows = await query
            .OrderByDescending(x => x.CreationTime)
            .ThenBy(x => x.DocumentName)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<LeaveSupportingDocumentDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await BaseQuery().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entity?.ToDto();
    }

    public async Task<LeaveSupportingDocumentLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default)
    {
        var applications = await _db.LeaveApplications
            .AsNoTracking()
            .Include(x => x.Employee)
            .OrderByDescending(x => x.FromDate)
            .Select(x => new HrmOptionDto(
                x.Id,
                (x.Employee != null ? x.Employee.EmployeeNo + " - " : string.Empty) +
                (x.Employee != null ? x.Employee.FirstName + " " + x.Employee.LastName : "Application") +
                " (" + x.FromDate.ToString("yyyy-MM-dd") + ")",
                x.Status))
            .ToListAsync(cancellationToken);
        return new LeaveSupportingDocumentLookupsDto(applications);
    }

    public async Task<LeaveSupportingDocumentDto> CreateAsync(
        LeaveSupportingDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureValidAsync(request, null, cancellationToken);

        var entity = new LeaveSupportingDocument
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);
        _db.LeaveSupportingDocuments.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LeaveSupportingDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveSupportingDocuments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveSupportingDocument), id);

        await EnsureValidAsync(request, id, cancellationToken);

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveSupportingDocuments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveSupportingDocument), id);
        _db.LeaveSupportingDocuments.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureValidAsync(
        LeaveSupportingDocumentRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (request.LeaveApplicationId is { } applicationId && applicationId != Guid.Empty &&
            !await _db.LeaveApplications.AnyAsync(x => x.Id == applicationId, cancellationToken))
        {
            throw new ValidationAppException("The selected leave application no longer exists.");
        }

        var path = request.DocumentPath.Trim();
        if (await _db.LeaveSupportingDocuments.AnyAsync(
                x => (excludeId == null || x.Id != excludeId.Value) && x.DocumentPath == path,
                cancellationToken))
        {
            throw new ValidationAppException("A supporting document already exists at this path.");
        }
    }

    private IQueryable<LeaveSupportingDocument> BaseQuery() =>
        _db.LeaveSupportingDocuments
            .AsNoTracking()
            .Include(x => x.LeaveApplication)
            .ThenInclude(x => x!.Employee)
            .Include(x => x.LeaveApplication)
            .ThenInclude(x => x!.LeaveType);

    private Task<LeaveSupportingDocument> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        BaseQuery().FirstAsync(x => x.Id == id, cancellationToken);
}
