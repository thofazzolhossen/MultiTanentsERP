using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM.DTOs;
using MultiTERP.Application.CRM.Interfaces;
using MultiTERP.Application.CRM.Mappings;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM.Services;

public sealed class CustomerTypesService : ICustomerTypesService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public CustomerTypesService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<CustomerTypesDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.CustomerTypes
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<CustomerTypesDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await _db.CustomerTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return row?.ToDto();
    }

    public async Task<CustomerTypesDto> CreateAsync(
        CustomerTypesRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = new CustomerTypes
        {
            TenantId = _currentUser.TenantId,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        entity.Apply(request);

        _db.CustomerTypes.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        CustomerTypesRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.CustomerTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(CustomerTypes), id);

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.CustomerTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(CustomerTypes), id);

        entity.IsDeleted = true;
        entity.DeleterId = _currentUser.UserId;
        entity.DeletionTime = _clock.UtcNow;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }
}
