using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

public sealed class ChartOfAccountsService : IChartOfAccountsService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public ChartOfAccountsService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ChartOfAccountDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var rows = await _db.ChartOfAccounts
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .OrderBy(a => a.Code)
            .ThenBy(a => a.Name)
            .ToListAsync(cancellationToken);

        var byId = rows.ToDictionary(a => a.Id);
        var childCounts = rows
            .Where(a => a.ParentAccountId.HasValue)
            .GroupBy(a => a.ParentAccountId!.Value)
            .ToDictionary(group => group.Key, group => group.Count());

        return rows
            .Select(row => row.ToDto(
                row.ParentAccountId is Guid parentId && byId.TryGetValue(parentId, out var parent)
                    ? parent
                    : null,
                childCounts.GetValueOrDefault(row.Id)))
            .ToList();
    }

    public async Task<ChartOfAccountDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var row = await _db.ChartOfAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id && a.TenantId == tenantId, cancellationToken);

        if (row is null)
        {
            return null;
        }

        ChartOfAccount? parent = null;
        if (row.ParentAccountId is Guid parentId)
        {
            parent = await _db.ChartOfAccounts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == parentId && a.TenantId == tenantId, cancellationToken);
        }

        var childCount = await _db.ChartOfAccounts
            .AsNoTracking()
            .CountAsync(a => a.TenantId == tenantId && a.ParentAccountId == row.Id, cancellationToken);

        return row.ToDto(parent, childCount);
    }

    public async Task<ChartOfAccountDto> CreateAsync(
        ChartOfAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var code = NormalizeCode(request.Code);

        await EnsureCodeIsUniqueAsync(tenantId, code, excludeId: null, cancellationToken);
        await ValidateParentAsync(tenantId, request.ParentAccountId, currentAccountId: null, request.AccountType, cancellationToken);

        var entity = new ChartOfAccount
        {
            TenantId = tenantId,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        entity.Apply(request, code);

        _db.ChartOfAccounts.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(entity.Id, cancellationToken) ?? entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        ChartOfAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var entity = await _db.ChartOfAccounts
            .FirstOrDefaultAsync(a => a.Id == id && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ChartOfAccount), id);

        var code = NormalizeCode(request.Code);
        await EnsureCodeIsUniqueAsync(tenantId, code, excludeId: id, cancellationToken);

        if (request.ParentAccountId == id)
        {
            throw new ValidationAppException("An account cannot be its own parent.");
        }

        await ValidateParentAsync(tenantId, request.ParentAccountId, id, request.AccountType, cancellationToken);

        if (entity.AccountType != request.AccountType)
        {
            var hasChildren = await _db.ChartOfAccounts
                .AnyAsync(a => a.TenantId == tenantId && a.ParentAccountId == id, cancellationToken);
            if (hasChildren)
            {
                throw new ValidationAppException("Remove or move the child accounts before changing this account's type.");
            }
        }

        entity.Apply(request, code);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var entity = await _db.ChartOfAccounts
            .FirstOrDefaultAsync(a => a.Id == id && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ChartOfAccount), id);

        var hasChildren = await _db.ChartOfAccounts
            .AnyAsync(a => a.TenantId == tenantId && a.ParentAccountId == id, cancellationToken);
        if (hasChildren)
        {
            throw new ValidationAppException("Remove or move the child accounts before deleting this account.");
        }

        entity.IsDeleted = true;
        entity.DeleterId = _currentUser.UserId;
        entity.DeletionTime = _clock.UtcNow;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    private Guid RequireTenantId() =>
        _currentUser.TenantId
        ?? throw new InvalidOperationException("A tenant is required to manage the chart of accounts.");

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    private async Task EnsureCodeIsUniqueAsync(
        Guid tenantId,
        string code,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var exists = await _db.ChartOfAccounts
            .AsNoTracking()
            .AnyAsync(a =>
                a.TenantId == tenantId &&
                a.Code == code &&
                (excludeId == null || a.Id != excludeId),
                cancellationToken);

        if (exists)
        {
            throw new ValidationAppException($"Account code '{code}' already exists.");
        }
    }

    private async Task ValidateParentAsync(
        Guid tenantId,
        Guid? parentAccountId,
        Guid? currentAccountId,
        AccountType accountType,
        CancellationToken cancellationToken)
    {
        if (parentAccountId is not Guid parentId)
        {
            return;
        }

        var accounts = await _db.ChartOfAccounts
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .Select(a => new { a.Id, a.ParentAccountId, a.AccountType })
            .ToListAsync(cancellationToken);

        var byId = accounts.ToDictionary(a => a.Id);
        if (!byId.TryGetValue(parentId, out var parent))
        {
            throw new ValidationAppException("The selected parent account no longer exists.");
        }

        if (parent.AccountType != accountType)
        {
            throw new ValidationAppException(
                $"A parent account must have the same account type as the child account ({accountType.ToDisplayName()}).");
        }

        if (currentAccountId is not Guid currentId)
        {
            return;
        }

        var visited = new HashSet<Guid>();
        var cursor = parent;
        while (cursor is not null)
        {
            if (cursor.Id == currentId)
            {
                throw new ValidationAppException("A parent account cannot be this account or one of its descendants.");
            }

            if (!visited.Add(cursor.Id))
            {
                break;
            }

            cursor = cursor.ParentAccountId is Guid nextId && byId.TryGetValue(nextId, out var next)
                ? next
                : null;
        }
    }
}
