using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

public sealed class CrmLeadsService : ICrmLeadsService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public CrmLeadsService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<CrmLeadsDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.CrmLeads
            .AsNoTracking()
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        var lookups = await LoadLookupsAsync(cancellationToken);

        return rows
            .Select(row => ToDto(row, lookups))
            .ToList();
    }

    public async Task<IReadOnlyList<CrmLeadsDto>> GetDealsAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.CrmLeads
            .AsNoTracking()
            .Where(x => x.IsConvertedToDeal)
            .OrderByDescending(x => x.ConvertedToDealTime)
            .ThenByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        var lookups = await LoadLookupsAsync(cancellationToken);

        return rows
            .Select(row => ToDto(row, lookups))
            .ToList();
    }

    public async Task<CrmLeadsDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await _db.CrmLeads
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (row is null)
        {
            return null;
        }

        var lookups = await LoadLookupsAsync(cancellationToken);

        return ToDto(row, lookups);
    }

    public async Task<CrmLeadsOptionsDto> GetOptionsAsync(CancellationToken cancellationToken = default)
    {
        var customerTypes = await _db.CustomerTypes
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new LeadOptionDto(x.Id, x.Name))
            .ToListAsync(cancellationToken);

        var leadSources = await _db.LeadSources
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new LeadOptionDto(x.Id, x.Name))
            .ToListAsync(cancellationToken);

        var leadStages = await _db.LeadStages
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new LeadOptionDto(x.Id, x.Name))
            .ToListAsync(cancellationToken);

        var services = await _db.Services
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new LeadOptionDto(x.Id, x.Name))
            .ToListAsync(cancellationToken);

        var users = await _db.Users
            .AsNoTracking()
            .Where(x => !x.IsHost && x.IsActive)
            .OrderBy(x => x.DisplayName)
            .Select(x => new LeadOptionDto(
                x.Id,
                string.IsNullOrWhiteSpace(x.DisplayName) ? x.Email : x.DisplayName))
            .ToListAsync(cancellationToken);

        return new CrmLeadsOptionsDto(customerTypes, leadSources, leadStages, services, users);
    }

    public async Task<CrmLeadsDto> CreateAsync(
        CrmLeadsRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var actorId = _currentUser.UserId;

        var entity = new CrmLeads
        {
            TenantId = _currentUser.TenantId,
            CreationTime = now,
            CreatorId = actorId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        entity.Apply(request);

        _db.CrmLeads.Add(entity);
        _db.LeadStageHistories.Add(new LeadStageHistories
        {
            TenantId = _currentUser.TenantId,
            LeadId = entity.Id,
            NewStageId = entity.LeadStageId,
            Remarks = "Lead created.",
            CreationTime = now,
            CreatorId = actorId
        });

        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(entity.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CrmLeads), entity.Id);
    }

    public async Task<CrmLeadsDto> ConvertToDealAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.CrmLeads.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(CrmLeads), id);

        if (!entity.IsConvertedToDeal)
        {
            var now = _clock.UtcNow;
            entity.IsConvertedToDeal = true;
            entity.ConvertedToDealTime ??= now;
            entity.LastModificationTime = now;
            entity.LastModifierId = _currentUser.UserId;
            entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

            await _db.SaveChangesAsync(cancellationToken);
        }

        return await GetAsync(entity.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CrmLeads), entity.Id);
    }

    public async Task<CrmLeadsDto> RevertDealAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.CrmLeads.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(CrmLeads), id);

        if (entity.IsConvertedToDeal)
        {
            entity.IsConvertedToDeal = false;
            entity.ConvertedToDealTime = null;
            entity.LastModificationTime = _clock.UtcNow;
            entity.LastModifierId = _currentUser.UserId;
            entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

            await _db.SaveChangesAsync(cancellationToken);
        }

        return await GetAsync(entity.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CrmLeads), entity.Id);
    }

    public async Task UpdateAsync(
        Guid id,
        CrmLeadsRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.CrmLeads.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(CrmLeads), id);

        var previousStageId = entity.LeadStageId;

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        if (previousStageId != entity.LeadStageId)
        {
            _db.LeadStageHistories.Add(new LeadStageHistories
            {
                TenantId = _currentUser.TenantId,
                LeadId = entity.Id,
                OldStageId = previousStageId,
                NewStageId = entity.LeadStageId,
                Remarks = "Stage changed from lead edit.",
                CreationTime = _clock.UtcNow,
                CreatorId = _currentUser.UserId
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.CrmLeads.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(CrmLeads), id);

        entity.IsDeleted = true;
        entity.DeleterId = _currentUser.UserId;
        entity.DeletionTime = _clock.UtcNow;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static CrmLeadsDto ToDto(CrmLeads row, CrmLeadLookups lookups) =>
        row.ToDto(
            NameOf(lookups.CustomerTypes, row.CustomerTypeId),
            NameOf(lookups.LeadSources, row.LeadSourceId),
            NameOf(lookups.LeadStages, row.LeadStageId),
            NameOf(lookups.Services, row.ServiceId),
            row.AssignedUserId is Guid userId ? NameOf(lookups.Users, userId) : null);

    private async Task<CrmLeadLookups> LoadLookupsAsync(CancellationToken cancellationToken)
    {
        var customerTypes = await _db.CustomerTypes
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var leadSources = await _db.LeadSources
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var leadStages = await _db.LeadStages
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var services = await _db.Services
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var users = await _db.Users
            .AsNoTracking()
            .Where(x => !x.IsHost)
            .ToDictionaryAsync(
                x => x.Id,
                x => string.IsNullOrWhiteSpace(x.DisplayName) ? x.Email : x.DisplayName,
                cancellationToken);

        return new CrmLeadLookups(customerTypes, leadSources, leadStages, services, users);
    }

    private static string NameOf(IReadOnlyDictionary<Guid, string> lookup, Guid id) =>
        lookup.TryGetValue(id, out var name) ? name : "-";

    private sealed record CrmLeadLookups(
        IReadOnlyDictionary<Guid, string> CustomerTypes,
        IReadOnlyDictionary<Guid, string> LeadSources,
        IReadOnlyDictionary<Guid, string> LeadStages,
        IReadOnlyDictionary<Guid, string> Services,
        IReadOnlyDictionary<Guid, string> Users);
}
