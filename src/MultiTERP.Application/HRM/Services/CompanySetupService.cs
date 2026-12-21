using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class CompanySetupService : ICompanySetupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public CompanySetupService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<CompanySetupDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        var company = await _db.CompanySetups
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        return company?.ToDto();
    }

    public async Task<CompanySetupDto> CreateAsync(
        CompanySetupRequest request,
        CancellationToken cancellationToken = default)
    {
        if (await _db.CompanySetups.AnyAsync(cancellationToken))
        {
            throw new ValidationAppException("Company setup already exists for this tenant.");
        }

        var company = new CompanySetup
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        company.Apply(request);

        _db.CompanySetups.Add(company);
        await _db.SaveChangesAsync(cancellationToken);

        return company.ToDto();
    }

    public async Task UpdateAsync(
        CompanySetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var company = await _db.CompanySetups.FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(CompanySetup), "current tenant");

        company.Apply(request);
        company.LastModificationTime = _clock.UtcNow;
        company.LastModifierId = _currentUser.UserId;
        company.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }
}
