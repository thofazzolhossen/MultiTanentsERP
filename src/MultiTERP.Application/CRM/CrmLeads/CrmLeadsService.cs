using System.Globalization;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Models;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

public sealed class CrmLeadsService : ICrmLeadsService
{
    private const int MaxExportRows = 50_000;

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

    public async Task<PagedResult<CrmLeadsDto>> GetPageAsync(
        CrmLeadsListRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, 500);
        var skip = request.Skip is int rowOffset ? Math.Max(rowOffset, 0) : (page - 1) * pageSize;

        var query = BuildQuery(request);
        var totalCount = await query.CountAsync(cancellationToken);

        if (totalCount == 0)
        {
            return new PagedResult<CrmLeadsDto>([], page, pageSize, 0);
        }

        var rows = await ApplySort(query, request)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var lookups = await LoadLookupsAsync(cancellationToken);

        return new PagedResult<CrmLeadsDto>(
            rows.Select(row => ToDto(row, lookups)).ToList(),
            (skip / pageSize) + 1,
            pageSize,
            totalCount);
    }

    public async Task<IReadOnlyList<CrmLeadsDto>> GetForExportAsync(
        CrmLeadsListRequest request,
        CancellationToken cancellationToken = default)
    {
        var rows = await ApplySort(BuildQuery(request), request)
            .Take(MaxExportRows)
            .ToListAsync(cancellationToken);

        var lookups = await LoadLookupsAsync(cancellationToken);

        return rows.Select(row => ToDto(row, lookups)).ToList();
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

    private IQueryable<CrmLeads> BuildQuery(CrmLeadsListRequest request)
    {
        var query = _db.CrmLeads.AsNoTracking();

        var search = request.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(x =>
                x.Name.Contains(search) ||
                x.CompanyName.Contains(search) ||
                x.Email.Contains(search) ||
                x.Phone.Contains(search) ||
                (x.ExternalId != null && x.ExternalId.Contains(search)) ||
                _db.LeadStages.Any(s => s.Id == x.LeadStageId && s.Name.Contains(search)) ||
                _db.LeadSources.Any(s => s.Id == x.LeadSourceId && s.Name.Contains(search)) ||
                _db.Users.Any(u => u.Id == x.AssignedUserId &&
                    (u.DisplayName.Contains(search) || u.Email.Contains(search))));
        }

        foreach (var filter in request.Filters.Take(20))
        {
            query = ApplyFilter(query, filter);
        }

        return query;
    }

    private IQueryable<CrmLeads> ApplyFilter(IQueryable<CrmLeads> query, CrmLeadsColumnFilter filter)
    {
        var type = (filter.Type ?? "contains").Trim().ToLowerInvariant();
        var value = filter.Value?.Trim();
        var valueTo = filter.ValueTo?.Trim();

        switch (filter.Field?.Trim().ToLowerInvariant())
        {
            case "name":
                return Text(query, type, value, x => x.Name);
            case "companyname":
                return Text(query, type, value, x => x.CompanyName);
            case "email":
                return Text(query, type, value, x => x.Email);
            case "phone":
                return Text(query, type, value, x => x.Phone);
            case "leadstagename":
                if (type is "blank" or "notblank" || string.IsNullOrEmpty(value))
                {
                    return query;
                }
                return type == "equals"
                    ? query.Where(x => _db.LeadStages.Any(s => s.Id == x.LeadStageId && s.Name == value))
                    : query.Where(x => _db.LeadStages.Any(s => s.Id == x.LeadStageId && s.Name.Contains(value)));
            case "leadsourcename":
                if (type is "blank" or "notblank" || string.IsNullOrEmpty(value))
                {
                    return query;
                }
                return type == "equals"
                    ? query.Where(x => _db.LeadSources.Any(s => s.Id == x.LeadSourceId && s.Name == value))
                    : query.Where(x => _db.LeadSources.Any(s => s.Id == x.LeadSourceId && s.Name.Contains(value)));
            case "assignedusername":
                if (type == "blank")
                {
                    return query.Where(x => x.AssignedUserId == null);
                }
                if (type == "notblank")
                {
                    return query.Where(x => x.AssignedUserId != null);
                }
                if (string.IsNullOrEmpty(value))
                {
                    return query;
                }
                return type == "equals"
                    ? query.Where(x => _db.Users.Any(u => u.Id == x.AssignedUserId &&
                        (u.DisplayName == value || u.Email == value)))
                    : query.Where(x => _db.Users.Any(u => u.Id == x.AssignedUserId &&
                        (u.DisplayName.Contains(value) || u.Email.Contains(value))));
            case "estimatedbudget":
                return FilterNumber(query, type, value, valueTo);
            case "nextfollowupdate":
                return FilterDate(query, type, value, valueTo);
            default:
                return query;
        }
    }

    private static IQueryable<CrmLeads> Text(
        IQueryable<CrmLeads> query,
        string type,
        string? value,
        Expression<Func<CrmLeads, string>> selector)
    {
        var body = selector.Body;
        var parameter = selector.Parameters[0];

        if (type == "blank")
        {
            return query.Where(Expression.Lambda<Func<CrmLeads, bool>>(
                Expression.Call(typeof(string), nameof(string.IsNullOrEmpty), null, body),
                parameter));
        }

        if (type == "notblank")
        {
            return query.Where(Expression.Lambda<Func<CrmLeads, bool>>(
                Expression.Not(Expression.Call(typeof(string), nameof(string.IsNullOrEmpty), null, body)),
                parameter));
        }

        if (string.IsNullOrEmpty(value))
        {
            return query;
        }

        var constant = Expression.Constant(value, typeof(string));
        Expression comparison = type switch
        {
            "equals" => Expression.Equal(body, constant),
            "notequal" => Expression.NotEqual(body, constant),
            "startswith" => Expression.Call(body, nameof(string.StartsWith), null, constant),
            "endswith" => Expression.Call(body, nameof(string.EndsWith), null, constant),
            "notcontains" => Expression.Not(Expression.Call(body, nameof(string.Contains), null, constant)),
            _ => Expression.Call(body, nameof(string.Contains), null, constant)
        };

        return query.Where(Expression.Lambda<Func<CrmLeads, bool>>(comparison, parameter));
    }

    private static IQueryable<CrmLeads> FilterNumber(
        IQueryable<CrmLeads> query,
        string type,
        string? value,
        string? valueTo)
    {
        if (type is "blank" or "notblank")
        {
            return query;
        }

        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var from))
        {
            return query;
        }

        return type switch
        {
            "notequal" => query.Where(x => x.EstimatedBudget != from),
            "lessthan" => query.Where(x => x.EstimatedBudget < from),
            "lessthanorequal" => query.Where(x => x.EstimatedBudget <= from),
            "greaterthan" => query.Where(x => x.EstimatedBudget > from),
            "greaterthanorequal" => query.Where(x => x.EstimatedBudget >= from),
            "inrange" when decimal.TryParse(valueTo, NumberStyles.Number, CultureInfo.InvariantCulture, out var to)
                => query.Where(x => x.EstimatedBudget >= from && x.EstimatedBudget <= to),
            _ => query.Where(x => x.EstimatedBudget == from)
        };
    }

    private static IQueryable<CrmLeads> FilterDate(
        IQueryable<CrmLeads> query,
        string type,
        string? value,
        string? valueTo)
    {
        if (type == "blank")
        {
            return query.Where(x => x.NextFollowUpDate == null);
        }

        if (type == "notblank")
        {
            return query.Where(x => x.NextFollowUpDate != null);
        }

        if (!TryParseDate(value, out var from))
        {
            return query;
        }

        return type switch
        {
            "notequal" => query.Where(x => x.NextFollowUpDate != from),
            "lessthan" => query.Where(x => x.NextFollowUpDate < from),
            "lessthanorequal" => query.Where(x => x.NextFollowUpDate <= from),
            "greaterthan" => query.Where(x => x.NextFollowUpDate > from),
            "greaterthanorequal" => query.Where(x => x.NextFollowUpDate >= from),
            "inrange" when TryParseDate(valueTo, out var to)
                => query.Where(x => x.NextFollowUpDate >= from && x.NextFollowUpDate <= to),
            _ => query.Where(x => x.NextFollowUpDate == from)
        };
    }

    private static bool TryParseDate(string? value, out DateTime parsed) =>
        DateTime.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
            out parsed);

    private IQueryable<CrmLeads> ApplySort(IQueryable<CrmLeads> query, CrmLeadsListRequest request)
    {
        var descending = string.Equals(request.SortDir, "desc", StringComparison.OrdinalIgnoreCase);

        var ordered = (request.SortBy ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "name" => Order(query, x => x.Name, descending),
            "companyname" => Order(query, x => x.CompanyName, descending),
            "email" => Order(query, x => x.Email, descending),
            "phone" => Order(query, x => x.Phone, descending),
            "leadstagename" => Order(query,
                x => _db.LeadStages.Where(s => s.Id == x.LeadStageId).Select(s => s.Name).FirstOrDefault(),
                descending),
            "leadsourcename" => Order(query,
                x => _db.LeadSources.Where(s => s.Id == x.LeadSourceId).Select(s => s.Name).FirstOrDefault(),
                descending),
            "assignedusername" => Order(query,
                x => _db.Users.Where(u => u.Id == x.AssignedUserId).Select(u => u.DisplayName).FirstOrDefault(),
                descending),
            "estimatedbudget" => Order(query, x => x.EstimatedBudget, descending),
            "nextfollowupdate" => Order(query, x => x.NextFollowUpDate, descending),
            "isconvertedtodeal" => Order(query, x => x.IsConvertedToDeal, descending),
            "creationtime" => Order(query, x => x.CreationTime, descending),
            _ => query.OrderByDescending(x => x.CreationTime)
        };

        // Stable tie-breaker so paging never repeats or skips a row.
        return ordered.ThenBy(x => x.Id);
    }

    private static IOrderedQueryable<CrmLeads> Order<T>(
        IQueryable<CrmLeads> query,
        Expression<Func<CrmLeads, T>> keySelector,
        bool descending) =>
        descending ? query.OrderByDescending(keySelector) : query.OrderBy(keySelector);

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
