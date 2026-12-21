using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

public sealed class LeadStageHistoriesService : ILeadStageHistoriesService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeadStageHistoriesService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeadStageHistoriesDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var rows = await _db.LeadStageHistories
            .AsNoTracking()
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        var leads = await _db.CrmLeads
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var stages = await _db.LeadStages
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var creators = await LoadCreatorNamesAsync(rows.Select(x => x.CreatorId), cancellationToken);

        return rows
            .Select(row => row.ToDto(
                NameOf(leads, row.LeadId),
                row.OldStageId is Guid oldStageId ? NameOf(stages, oldStageId) : null,
                NameOf(stages, row.NewStageId),
                row.CreatorId is Guid creatorId ? NameOf(creators, creatorId) : null))
            .ToList();
    }

    public async Task<IReadOnlyList<LeadStageHistoriesDto>> GetByLeadAsync(
        Guid leadId,
        CancellationToken cancellationToken = default)
    {
        var rows = await _db.LeadStageHistories
            .AsNoTracking()
            .Where(x => x.LeadId == leadId)
            .OrderBy(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
        {
            return [];
        }

        var leadName = await _db.CrmLeads
            .AsNoTracking()
            .Where(x => x.Id == leadId)
            .Select(x => x.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "-";

        var stageIds = rows
            .SelectMany(row => new[] { row.NewStageId, row.OldStageId ?? Guid.Empty })
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        var stages = await _db.LeadStages
            .AsNoTracking()
            .Where(x => stageIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var creators = await LoadCreatorNamesAsync(rows.Select(x => x.CreatorId), cancellationToken);

        return rows
            .Select(row => row.ToDto(
                leadName,
                row.OldStageId is Guid oldStageId ? NameOf(stages, oldStageId) : null,
                NameOf(stages, row.NewStageId),
                row.CreatorId is Guid creatorId ? NameOf(creators, creatorId) : null))
            .ToList();
    }

    public async Task<LeadStageHistoriesDto?> GetAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var row = await _db.LeadStageHistories
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (row is null)
        {
            return null;
        }

        var leadName = await _db.CrmLeads
            .AsNoTracking()
            .Where(x => x.Id == row.LeadId)
            .Select(x => x.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "-";

        var stageNames = await _db.LeadStages
            .AsNoTracking()
            .Where(x => x.Id == row.NewStageId || x.Id == row.OldStageId)
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var creators = await LoadCreatorNamesAsync([row.CreatorId], cancellationToken);

        return row.ToDto(
            leadName,
            row.OldStageId is Guid oldStageId ? NameOf(stageNames, oldStageId) : null,
            NameOf(stageNames, row.NewStageId),
            row.CreatorId is Guid creatorId ? NameOf(creators, creatorId) : null);
    }

    public async Task<LeadStageHistoriesOptionsDto> GetOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var leads = await _db.CrmLeads
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => new LeadStageHistoriesOptionDto(x.Id, x.Name))
                .ToListAsync(cancellationToken);

            var stages = await _db.LeadStages
                .AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.Name)
                .Select(x => new LeadStageHistoriesOptionDto(x.Id, x.Name))
                .ToListAsync(cancellationToken);

            return new LeadStageHistoriesOptionsDto(leads, stages);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The browser navigated away or aborted the AJAX request while
            // the lookups were loading. Nothing to return to the caller.
            return new LeadStageHistoriesOptionsDto([], []);
        }
    }

    public async Task<LeadStageHistoriesDto> CreateAsync(
        LeadStageHistoriesRequest request,
        CancellationToken cancellationToken = default)
    {
        var leadExists = await _db.CrmLeads
            .AsNoTracking()
            .AnyAsync(x => x.Id == request.LeadId, cancellationToken);

        if (!leadExists)
        {
            throw new NotFoundException(nameof(CrmLeads), request.LeadId);
        }

        var newStageExists = await _db.LeadStages
            .AsNoTracking()
            .AnyAsync(x => x.Id == request.NewStageId, cancellationToken);

        if (!newStageExists)
        {
            throw new NotFoundException(nameof(LeadStages), request.NewStageId);
        }

        if (request.OldStageId is Guid oldStageId)
        {
            var oldStageExists = await _db.LeadStages
                .AsNoTracking()
                .AnyAsync(x => x.Id == oldStageId, cancellationToken);

            if (!oldStageExists)
            {
                throw new NotFoundException(nameof(LeadStages), oldStageId);
            }
        }

        var entity = new LeadStageHistories
        {
            TenantId = _currentUser.TenantId,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId
        };

        entity.Apply(request);

        _db.LeadStageHistories.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(entity.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeadStageHistories), entity.Id);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeadStageHistories
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeadStageHistories), id);

        _db.LeadStageHistories.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyDictionary<Guid, string>> LoadCreatorNamesAsync(
        IEnumerable<Guid?> creatorIds,
        CancellationToken cancellationToken)
    {
        var ids = creatorIds
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await _db.Users
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(
                x => x.Id,
                x => string.IsNullOrWhiteSpace(x.DisplayName) ? x.Email : x.DisplayName,
                cancellationToken);
    }

    private static string NameOf(IReadOnlyDictionary<Guid, string> lookup, Guid id) =>
        lookup.TryGetValue(id, out var name) ? name : "-";
}
