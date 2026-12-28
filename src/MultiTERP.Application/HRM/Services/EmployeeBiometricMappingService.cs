using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class EmployeeBiometricMappingService : IEmployeeBiometricMappingService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeBiometricMappingService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeBiometricMappingDto>> GetAllAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _db.EmployeeBiometricMappings
            .AsNoTracking()
            .Include(x => x.Employee)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.BiometricId.ToLower().Contains(term) ||
                (x.Employee != null && x.Employee.EmployeeNo.ToLower().Contains(term)) ||
                (x.Employee != null && x.Employee.FirstName.ToLower().Contains(term)) ||
                (x.Employee != null && x.Employee.LastName.ToLower().Contains(term)));
        }

        var rows = await query
            .OrderBy(x => x.Employee!.EmployeeNo)
            .ThenBy(x => x.BiometricId)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<EmployeeBiometricMappingDto?> GetAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        (await _db.EmployeeBiometricMappings
            .AsNoTracking()
            .Include(x => x.Employee)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public Task<DailyAttendanceLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        DailyAttendanceLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeBiometricMappingDto> CreateAsync(
        EmployeeBiometricMappingRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");

        var biometricId = request.BiometricId.Trim();
        await EnsureUniqueAsync(biometricId, null, cancellationToken);

        var now = _clock.UtcNow;
        var entity = new EmployeeBiometricMapping
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = employee.Id,
            BiometricId = biometricId,
            Remarks = Normalize(request.Remarks),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        entity.ApplyOrganizationScope(request);

        _db.EmployeeBiometricMappings.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeeBiometricMappingRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeBiometricMappings
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeBiometricMapping), id);

        var employeeExists = await _db.Employees
            .AnyAsync(x => x.Id == request.EmployeeId, cancellationToken);
        if (!employeeExists)
        {
            throw new ValidationAppException("The selected employee no longer exists.");
        }

        var biometricId = request.BiometricId.Trim();
        await EnsureUniqueAsync(biometricId, id, cancellationToken);

        entity.ApplyOrganizationScope(request);
        entity.EmployeeId = request.EmployeeId;
        entity.BiometricId = biometricId;
        entity.Remarks = Normalize(request.Remarks);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeBiometricMappings
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeBiometricMapping), id);

        _db.EmployeeBiometricMappings.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureUniqueAsync(
        string biometricId,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var normalized = biometricId.ToLowerInvariant();
        if (await _db.EmployeeBiometricMappings.AnyAsync(
                x => x.BiometricId.ToLower() == normalized &&
                     (excludeId == null || x.Id != excludeId.Value),
                cancellationToken))
        {
            throw new ValidationAppException($"Biometric ID '{biometricId}' is already mapped to an employee.");
        }
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
