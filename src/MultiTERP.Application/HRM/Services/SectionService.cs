using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class SectionService : ISectionService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public SectionService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<SectionDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await (
            from section in _db.Sections.AsNoTracking()
            join department in _db.Departments.AsNoTracking()
                on section.DepartmentId equals department.Id into departments
            from department in departments.DefaultIfEmpty()
            orderby department == null ? string.Empty : department.Name, section.Name
            select new
            {
                Section = section,
                DepartmentName = department == null ? null : department.Name
            }
        ).ToListAsync(cancellationToken);

        return rows.Select(row => row.Section.ToDto(row.DepartmentName)).ToList();
    }

    public async Task<SectionDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await (
            from section in _db.Sections.AsNoTracking()
            join department in _db.Departments.AsNoTracking()
                on section.DepartmentId equals department.Id into departments
            from department in departments.DefaultIfEmpty()
            where section.Id == id
            select new
            {
                Section = section,
                DepartmentName = department == null ? null : department.Name
            }
        ).FirstOrDefaultAsync(cancellationToken);

        return row?.Section.ToDto(row.DepartmentName);
    }

    public async Task<SectionDto> CreateAsync(SectionRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.Sections.AnyAsync(s => s.Code == code, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Section code '{code}' already exists.");
        }

        await EnsureDepartmentExistsAsync(request.DepartmentId, cancellationToken);

        var section = new Section
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        section.Apply(request);

        _db.Sections.Add(section);
        await _db.SaveChangesAsync(cancellationToken);

        var departmentName = await GetDepartmentNameAsync(section.DepartmentId, cancellationToken);
        return section.ToDto(departmentName);
    }

    public async Task UpdateAsync(Guid id, SectionRequest request, CancellationToken cancellationToken = default)
    {
        var section = await _db.Sections.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Section), id);

        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.Sections
            .AnyAsync(s => s.Code == code && s.Id != id, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Section code '{code}' already exists.");
        }

        await EnsureDepartmentExistsAsync(request.DepartmentId, cancellationToken);

        section.Apply(request);
        section.LastModificationTime = _clock.UtcNow;
        section.LastModifierId = _currentUser.UserId;
        section.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var section = await _db.Sections.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Section), id);

        _db.Sections.Remove(section);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureDepartmentExistsAsync(Guid departmentId, CancellationToken cancellationToken)
    {
        var exists = await _db.Departments.AnyAsync(d => d.Id == departmentId, cancellationToken);
        if (!exists)
        {
            throw new ValidationAppException("Selected department was not found.");
        }
    }

    private async Task<string?> GetDepartmentNameAsync(Guid departmentId, CancellationToken cancellationToken)
    {
        return await _db.Departments
            .AsNoTracking()
            .Where(d => d.Id == departmentId)
            .Select(d => d.Name)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
