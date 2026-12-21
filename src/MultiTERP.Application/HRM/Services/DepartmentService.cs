using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class DepartmentService : IDepartmentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public DepartmentService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<DepartmentDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var departments = await _db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);

        var counts = await _db.Employees
            .AsNoTracking()
            .Where(e => e.DepartmentId != null)
            .GroupBy(e => e.DepartmentId!.Value)
            .Select(g => new { DepartmentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.DepartmentId, x => x.Count, cancellationToken);

        return departments
            .Select(d => d.ToDto(counts.GetValueOrDefault(d.Id)))
            .ToList();
    }

    public async Task<DepartmentDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var department = await _db.Departments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (department is null)
        {
            return null;
        }

        var count = await _db.Employees.CountAsync(e => e.DepartmentId == id, cancellationToken);
        return department.ToDto(count);
    }

    public async Task<DepartmentDto> CreateAsync(DepartmentRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.Departments.AnyAsync(d => d.Code == code, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Department code '{code}' already exists.");
        }

        var department = new Department
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        department.Apply(request);

        _db.Departments.Add(department);
        await _db.SaveChangesAsync(cancellationToken);

        return department.ToDto(0);
    }

    public async Task UpdateAsync(Guid id, DepartmentRequest request, CancellationToken cancellationToken = default)
    {
        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Department), id);

        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.Departments
            .AnyAsync(d => d.Code == code && d.Id != id, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Department code '{code}' already exists.");
        }

        department.Apply(request);
        department.LastModificationTime = _clock.UtcNow;
        department.LastModifierId = _currentUser.UserId;
        department.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Department), id);

        var hasSections = await _db.Sections.AnyAsync(s => s.DepartmentId == id, cancellationToken);
        if (hasSections)
        {
            throw new ValidationAppException("Move or delete sections belonging to this department before deleting it.");
        }

        var hasEmployees = await _db.Employees.AnyAsync(e => e.DepartmentId == id, cancellationToken);
        if (hasEmployees)
        {
            throw new ValidationAppException("Move employees to another department before deleting this one.");
        }

        _db.Departments.Remove(department);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
