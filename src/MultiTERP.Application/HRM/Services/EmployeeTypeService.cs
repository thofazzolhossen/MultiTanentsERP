using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class EmployeeTypeService : IEmployeeTypeService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeTypeService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeTypeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var types = await _db.EmployeeTypes
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);

        return types.Select(t => t.ToDto()).ToList();
    }

    public async Task<EmployeeTypeDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var type = await _db.EmployeeTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        return type?.ToDto();
    }

    public async Task<EmployeeTypeDto> CreateAsync(EmployeeTypeRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.EmployeeTypes.AnyAsync(t => t.Code == code, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Employee type code '{code}' already exists.");
        }

        var type = new EmployeeType
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        type.Apply(request);

        _db.EmployeeTypes.Add(type);
        await _db.SaveChangesAsync(cancellationToken);

        return type.ToDto();
    }

    public async Task UpdateAsync(Guid id, EmployeeTypeRequest request, CancellationToken cancellationToken = default)
    {
        var type = await _db.EmployeeTypes.FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeType), id);

        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.EmployeeTypes
            .AnyAsync(t => t.Code == code && t.Id != id, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Employee type code '{code}' already exists.");
        }

        type.Apply(request);
        type.LastModificationTime = _clock.UtcNow;
        type.LastModifierId = _currentUser.UserId;
        type.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var type = await _db.EmployeeTypes.FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeType), id);

        _db.EmployeeTypes.Remove(type);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
