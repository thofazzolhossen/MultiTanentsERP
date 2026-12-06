using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM.DTOs;
using MultiTERP.Application.CRM.Interfaces;
using MultiTERP.Application.CRM.Mappings;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM.Services;

public sealed class LeadService : ILeadService
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public LeadService(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeadDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var leads = await _db.Leads
            .AsNoTracking()
            .OrderByDescending(l => l.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return leads.Select(l => l.ToDto()).ToList();
    }

    public async Task<LeadDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var lead = await _db.Leads
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        return lead?.ToDto();
    }

    public async Task<LeadDto> CreateAsync(LeadRequest request, CancellationToken cancellationToken = default)
    {
        var lead = new Lead();
        lead.Apply(request);

        _db.Leads.Add(lead);
        await _db.SaveChangesAsync(cancellationToken);

        return lead.ToDto();
    }

    public async Task UpdateAsync(Guid id, LeadRequest request, CancellationToken cancellationToken = default)
    {
        var lead = await _db.Leads.FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Lead), id);

        lead.Apply(request);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var lead = await _db.Leads.FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Lead), id);

        lead.IsDeleted = true;
        lead.DeletedAtUtc = _clock.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }
}
