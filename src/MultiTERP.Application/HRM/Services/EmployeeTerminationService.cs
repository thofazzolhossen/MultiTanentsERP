using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class EmployeeTerminationService : IEmployeeTerminationService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeTerminationService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeTerminationDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.EmployeeTerminations
            .AsNoTracking()
            .Include(x => x.Employee)
            .OrderByDescending(x => x.TerminationDate)
            .ThenByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<EmployeeTerminationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeTerminations
            .AsNoTracking()
            .Include(x => x.Employee)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity?.ToDto();
    }

    public Task<EmployeeMovementLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        EmployeeLifecycleLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeTerminationDto> CreateAsync(
        EmployeeTerminationRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await GetEmployeeAsync(request.EmployeeId, cancellationToken);

        var now = _clock.UtcNow;
        var entity = new EmployeeTermination
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        entity.Apply(request);
        ApplyToEmployee(employee, entity, now);

        _db.EmployeeTerminations.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeeTerminationRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeTerminations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeTermination), id);

        var previousEmployeeId = entity.EmployeeId;
        var employee = await GetEmployeeAsync(request.EmployeeId, cancellationToken);
        var now = _clock.UtcNow;

        entity.Apply(request);
        entity.LastModificationTime = now;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        if (previousEmployeeId != request.EmployeeId)
        {
            await RestoreEmployeeAsync(previousEmployeeId, id, now, cancellationToken);
        }

        ApplyToEmployee(employee, entity, now);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeTerminations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeTermination), id);

        _db.EmployeeTerminations.Remove(entity);
        await RestoreEmployeeAsync(entity.EmployeeId, id, _clock.UtcNow, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Employee> GetEmployeeAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await _db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken)
        ?? throw new ValidationAppException("Select a valid employee.");

    private async Task RestoreEmployeeAsync(
        Guid employeeId,
        Guid excludedTerminationId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken);
        if (employee is null)
        {
            return;
        }

        var latest = await _db.EmployeeTerminations
            .AsNoTracking()
            .Where(x => x.EmployeeId == employeeId && x.Id != excludedTerminationId)
            .OrderByDescending(x => x.TerminationDate)
            .ThenByDescending(x => x.CreationTime)
            .FirstOrDefaultAsync(cancellationToken);

        if (latest is not null)
        {
            ApplyToEmployee(employee, latest, now);
            return;
        }

        employee.EmploymentStatus = "Active";
        employee.IsActive = true;
        employee.TerminationDate = null;
        employee.TerminationReason = null;
        employee.ResignationDate = null;
        employee.LastModificationTime = now;
        employee.ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }

    private static void ApplyToEmployee(Employee employee, EmployeeTermination termination, DateTime now)
    {
        var type = termination.TerminationType;
        var resignation = string.Equals(type, "Resignation", StringComparison.OrdinalIgnoreCase);
        var retirement = string.Equals(type, "Retirement", StringComparison.OrdinalIgnoreCase);

        employee.EmploymentStatus = resignation ? "Resigned" : retirement ? "Retired" : "Terminated";
        employee.IsActive = false;
        employee.TerminationDate = termination.TerminationDate;
        employee.TerminationReason = termination.Reason;
        employee.ResignationDate = resignation ? termination.TerminationDate : null;

        employee.LastModificationTime = now;
        employee.ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }
}
