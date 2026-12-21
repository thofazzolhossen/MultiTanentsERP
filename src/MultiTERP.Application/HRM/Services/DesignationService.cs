using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class DesignationService : IDesignationService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public DesignationService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<DesignationDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var designations = await _db.Designations
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);

        return designations.Select(d => d.ToDto()).ToList();
    }

    public async Task<DesignationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var designation = await _db.Designations
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        return designation?.ToDto();
    }

    public async Task<DesignationDto> CreateAsync(DesignationRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.Designations.AnyAsync(d => d.Code == code, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Designation code '{code}' already exists.");
        }

        var designation = new Designation
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        designation.Apply(request);

        _db.Designations.Add(designation);
        await _db.SaveChangesAsync(cancellationToken);

        return designation.ToDto();
    }

    public async Task UpdateAsync(Guid id, DesignationRequest request, CancellationToken cancellationToken = default)
    {
        var designation = await _db.Designations.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Designation), id);

        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.Designations
            .AnyAsync(d => d.Code == code && d.Id != id, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Designation code '{code}' already exists.");
        }

        designation.Apply(request);
        designation.LastModificationTime = _clock.UtcNow;
        designation.LastModifierId = _currentUser.UserId;
        designation.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var designation = await _db.Designations.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Designation), id);

        _db.Designations.Remove(designation);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
