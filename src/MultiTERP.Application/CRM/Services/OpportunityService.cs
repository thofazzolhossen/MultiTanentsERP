using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM.DTOs;
using MultiTERP.Application.CRM.Interfaces;
using MultiTERP.Application.CRM.Mappings;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM.Services;

public sealed class OpportunityService : IOpportunityService
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public OpportunityService(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<OpportunityDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await (
            from opportunity in _db.Opportunities.AsNoTracking()
            join customer in _db.Customers.AsNoTracking() on opportunity.CustomerId equals customer.Id
            orderby opportunity.Name
            select new { Opportunity = opportunity, CustomerName = customer.Name }
        ).ToListAsync(cancellationToken);

        return rows.Select(r => r.Opportunity.ToDto(r.CustomerName)).ToList();
    }

    public async Task<OpportunityDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await (
            from opportunity in _db.Opportunities.AsNoTracking()
            join customer in _db.Customers.AsNoTracking() on opportunity.CustomerId equals customer.Id
            where opportunity.Id == id
            select new { Opportunity = opportunity, CustomerName = customer.Name }
        ).FirstOrDefaultAsync(cancellationToken);

        return row?.Opportunity.ToDto(row.CustomerName);
    }

    public async Task<OpportunityDto> CreateAsync(OpportunityRequest request, CancellationToken cancellationToken = default)
    {
        var customer = await _db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken)
            ?? throw new ValidationAppException("Select a customer that belongs to your tenant.");

        var opportunity = new Opportunity();
        opportunity.Apply(request);

        _db.Opportunities.Add(opportunity);
        await _db.SaveChangesAsync(cancellationToken);

        return opportunity.ToDto(customer.Name);
    }

    public async Task UpdateAsync(Guid id, OpportunityRequest request, CancellationToken cancellationToken = default)
    {
        var opportunity = await _db.Opportunities.FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Opportunity), id);

        var customerExists = await _db.Customers.AnyAsync(c => c.Id == request.CustomerId, cancellationToken);
        if (!customerExists)
        {
            throw new ValidationAppException("Select a customer that belongs to your tenant.");
        }

        opportunity.Apply(request);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var opportunity = await _db.Opportunities.FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Opportunity), id);

        opportunity.IsDeleted = true;
        opportunity.DeletedAtUtc = _clock.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }
}
