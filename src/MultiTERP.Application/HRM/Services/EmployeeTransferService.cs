using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class EmployeeTransferService : IEmployeeTransferService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeTransferService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeTransferDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await QueryTransfers()
            .AsNoTracking()
            .OrderByDescending(x => x.TransferDate)
            .ThenByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<EmployeeTransferDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await QueryTransfers().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public Task<EmployeeMovementLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        EmployeeLifecycleLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeTransferDto> CreateAsync(
        EmployeeTransferRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await GetEmployeeAsync(request.EmployeeId, cancellationToken);
        await EnsureReferencesAsync(request, cancellationToken);
        FillMissingFrom(request, employee);

        var now = _clock.UtcNow;
        var entity = new EmployeeTransfer
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        entity.Apply(request);
        await ApplyToEmployeeAsync(employee, request, now, cancellationToken);

        _db.EmployeeTransfers.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeeTransferRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeTransfers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeTransfer), id);

        var previousEmployeeId = entity.EmployeeId;
        var employee = await GetEmployeeAsync(request.EmployeeId, cancellationToken);
        await EnsureReferencesAsync(request, cancellationToken);

        var now = _clock.UtcNow;
        if (previousEmployeeId != request.EmployeeId)
        {
            await RestoreEmployeeAsync(previousEmployeeId, entity, now, cancellationToken);
            FillMissingFrom(request, employee);
        }
        else
        {
            PreserveFrom(entity, request);
        }

        entity.Apply(request);
        entity.LastModificationTime = now;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await ApplyToEmployeeAsync(employee, request, now, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeTransfers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeTransfer), id);

        var now = _clock.UtcNow;
        await RestoreEmployeeAsync(entity.EmployeeId, entity, now, cancellationToken);
        _db.EmployeeTransfers.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<EmployeeTransfer> QueryTransfers() =>
        _db.EmployeeTransfers
            .Include(x => x.Employee)
            .Include(x => x.FromBranch)
            .Include(x => x.ToBranch)
            .Include(x => x.FromDepartment)
            .Include(x => x.ToDepartment)
            .Include(x => x.FromSection)
            .Include(x => x.ToSection)
            .Include(x => x.FromDesignation)
            .Include(x => x.ToDesignation);

    private async Task<Employee> GetEmployeeAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await _db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken)
        ?? throw new ValidationAppException("Select a valid employee.");

    private async Task EnsureReferencesAsync(EmployeeTransferRequest request, CancellationToken cancellationToken)
    {
        if (request.ToBranchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == request.ToBranchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected branch no longer exists.");
        }

        if (request.ToDepartmentId.HasValue &&
            !await _db.Departments.AnyAsync(x => x.Id == request.ToDepartmentId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected department no longer exists.");
        }

        if (request.ToSectionId.HasValue &&
            !await _db.Sections.AnyAsync(x => x.Id == request.ToSectionId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected section no longer exists.");
        }

        if (request.ToDesignationId.HasValue &&
            !await _db.Designations.AnyAsync(x => x.Id == request.ToDesignationId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected designation no longer exists.");
        }
    }

    private static void FillMissingFrom(EmployeeTransferRequest request, Employee employee)
    {
        request.FromBranchId ??= employee.BranchId;
        request.FromDepartmentId ??= employee.DepartmentId;
        request.FromSectionId ??= employee.SectionId;
        request.FromDesignationId ??= employee.DesignationId;
    }

    private static void PreserveFrom(EmployeeTransfer entity, EmployeeTransferRequest request)
    {
        request.FromBranchId ??= entity.FromBranchId;
        request.FromDepartmentId ??= entity.FromDepartmentId;
        request.FromSectionId ??= entity.FromSectionId;
        request.FromDesignationId ??= entity.FromDesignationId;
    }

    private async Task RestoreEmployeeAsync(
        Guid employeeId,
        EmployeeTransfer transfer,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken);
        if (employee is null)
        {
            return;
        }

        employee.BranchId = transfer.FromBranchId;
        employee.DepartmentId = transfer.FromDepartmentId;
        employee.SectionId = transfer.FromSectionId;
        employee.DesignationId = transfer.FromDesignationId;
        employee.Designation = transfer.FromDesignationId.HasValue
            ? await _db.Designations
                .Where(x => x.Id == transfer.FromDesignationId.Value)
                .Select(x => x.Name)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        employee.LastModificationTime = now;
        employee.ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }

    private async Task ApplyToEmployeeAsync(
        Employee employee,
        EmployeeTransferRequest request,
        DateTime now,
        CancellationToken cancellationToken)
    {
        if (request.ToBranchId.HasValue)
        {
            employee.BranchId = request.ToBranchId;
        }

        if (request.ToDepartmentId.HasValue)
        {
            employee.DepartmentId = request.ToDepartmentId;
        }

        if (request.ToSectionId.HasValue)
        {
            employee.SectionId = request.ToSectionId;
        }

        if (request.ToDesignationId.HasValue)
        {
            employee.DesignationId = request.ToDesignationId;
            employee.Designation = await _db.Designations
                .Where(x => x.Id == request.ToDesignationId.Value)
                .Select(x => x.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        employee.LastModificationTime = now;
        employee.ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }
}
