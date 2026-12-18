using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

public sealed class VoucherEntriesService : IVoucherEntriesService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public VoucherEntriesService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<VoucherEntriesPageDto> GetPageAsync(CancellationToken cancellationToken = default)
    {
        var summary = await GetSummaryAsync(cancellationToken);
        var accounts = await GetAccountsAsync(cancellationToken);
        return new VoucherEntriesPageDto(summary, accounts, _clock.UtcNow.Date);
    }

    public async Task<VoucherSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var rows = await _db.Vouchers
            .AsNoTracking()
            .Where(voucher => voucher.TenantId == tenantId)
            .Select(voucher => new { voucher.Status, voucher.TotalDebit })
            .ToListAsync(cancellationToken);

        var count = rows.Count;
        var draftCount = rows.Count(row => row.Status == VoucherStatus.Draft);
        var postedCount = rows.Count(row => row.Status == VoucherStatus.Posted);
        var totalValue = Round(rows.Sum(row => row.TotalDebit));

        var insight = count == 0
            ? "No vouchers have been recorded yet. Every voucher must balance total debits and credits."
            : $"{count} {(count == 1 ? "voucher" : "vouchers")} recorded with {postedCount} posted and {draftCount} draft. Total debits {totalValue.ToString("N2", CultureInfo.InvariantCulture)}.";

        return new VoucherSummaryDto(count, draftCount, postedCount, totalValue, insight);
    }

    public async Task<IReadOnlyList<VoucherAccountOptionDto>> GetAccountsAsync(
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var rows = await _db.ChartOfAccounts
            .AsNoTracking()
            .Where(account => account.TenantId == tenantId)
            .OrderBy(account => account.Code)
            .ThenBy(account => account.Name)
            .Select(account => new
            {
                account.Id,
                account.Code,
                account.Name,
                account.AccountType,
                account.IsActive
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(account => new VoucherAccountOptionDto(
                account.Id,
                account.Code,
                account.Name,
                account.AccountType,
                account.AccountType.ToDisplayName(),
                account.IsActive))
            .ToList();
    }

    public async Task<IReadOnlyList<VoucherListDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var rows = await _db.Vouchers
            .AsNoTracking()
            .Where(voucher => voucher.TenantId == tenantId)
            .Select(voucher => new
            {
                Voucher = voucher,
                LineCount = voucher.Lines.Count()
            })
            .OrderByDescending(row => row.Voucher.VoucherDate)
            .ThenByDescending(row => row.Voucher.VoucherNumber)
            .ToListAsync(cancellationToken);

        var creators = await LoadUserNamesAsync(
            rows.Select(row => row.Voucher.CreatorId),
            cancellationToken);

        return rows
            .Select(row => row.Voucher.ToListDto(
                row.LineCount,
                FindCreatorName(creators, row.Voucher.CreatorId)))
            .ToList();
    }

    public async Task<VoucherDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var entity = await _db.Vouchers
            .AsNoTracking()
            .Include(voucher => voucher.Lines)
            .FirstOrDefaultAsync(
                voucher => voucher.Id == id && voucher.TenantId == tenantId,
                cancellationToken);

        if (entity is null)
        {
            return null;
        }

        var accounts = await LoadAccountsAsync(
            tenantId,
            entity.Lines.Select(line => line.AccountId),
            cancellationToken);
        var creators = await LoadUserNamesAsync([entity.CreatorId], cancellationToken);

        return entity.ToDto(accounts, FindCreatorName(creators, entity.CreatorId));
    }

    public async Task<VoucherDto> CreateAsync(
        VoucherRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        ValidateRequestEnvelope(request);

        var voucherDate = NormalizeDate(request.VoucherDate);
        var preparedLines = await PrepareLinesAsync(tenantId, request.Lines, cancellationToken);
        var now = _clock.UtcNow;
        var userId = _currentUser.UserId;

        var entity = new Voucher
        {
            TenantId = tenantId,
            VoucherNumber = await NextVoucherNumberAsync(tenantId, voucherDate.Year, cancellationToken),
            VoucherType = request.VoucherType,
            Status = request.Status,
            VoucherDate = voucherDate,
            Reference = Clean(request.Reference),
            Notes = Clean(request.Notes),
            TotalDebit = Round(preparedLines.Sum(line => line.DebitAmount)),
            TotalCredit = Round(preparedLines.Sum(line => line.CreditAmount)),
            CreationTime = now,
            CreatorId = userId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        foreach (var line in preparedLines)
        {
            entity.Lines.Add(CreateLine(tenantId, entity.Id, line, now, userId));
        }

        _db.Vouchers.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(entity.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Voucher), entity.Id);
    }

    public async Task UpdateAsync(
        Guid id,
        VoucherRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        ValidateRequestEnvelope(request);

        var entity = await _db.Vouchers
            .Include(voucher => voucher.Lines)
            .FirstOrDefaultAsync(
                voucher => voucher.Id == id && voucher.TenantId == tenantId,
                cancellationToken)
            ?? throw new NotFoundException(nameof(Voucher), id);

        if (entity.Status == VoucherStatus.Posted)
        {
            throw new ValidationAppException("Posted vouchers cannot be edited.");
        }

        var voucherDate = NormalizeDate(request.VoucherDate);
        var preparedLines = await PrepareLinesAsync(tenantId, request.Lines, cancellationToken);
        var now = _clock.UtcNow;
        var userId = _currentUser.UserId;

        entity.VoucherType = request.VoucherType;
        entity.Status = request.Status;
        entity.VoucherDate = voucherDate;
        entity.Reference = Clean(request.Reference);
        entity.Notes = Clean(request.Notes);
        entity.TotalDebit = Round(preparedLines.Sum(line => line.DebitAmount));
        entity.TotalCredit = Round(preparedLines.Sum(line => line.CreditAmount));
        entity.LastModificationTime = now;
        entity.LastModifierId = userId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        foreach (var existingLine in entity.Lines)
        {
            existingLine.IsDeleted = true;
            existingLine.DeleterId = userId;
            existingLine.DeletionTime = now;
            existingLine.LastModificationTime = now;
            existingLine.LastModifierId = userId;
            existingLine.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }

        foreach (var line in preparedLines)
        {
            _db.VoucherLines.Add(CreateLine(tenantId, entity.Id, line, now, userId));
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var entity = await _db.Vouchers
            .Include(voucher => voucher.Lines)
            .FirstOrDefaultAsync(
                voucher => voucher.Id == id && voucher.TenantId == tenantId,
                cancellationToken)
            ?? throw new NotFoundException(nameof(Voucher), id);

        if (entity.Status == VoucherStatus.Posted)
        {
            throw new ValidationAppException("Posted vouchers cannot be deleted.");
        }

        var now = _clock.UtcNow;
        var userId = _currentUser.UserId;

        entity.IsDeleted = true;
        entity.DeleterId = userId;
        entity.DeletionTime = now;
        entity.LastModificationTime = now;
        entity.LastModifierId = userId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        foreach (var line in entity.Lines)
        {
            line.IsDeleted = true;
            line.DeleterId = userId;
            line.DeletionTime = now;
            line.LastModificationTime = now;
            line.LastModifierId = userId;
            line.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private Guid RequireTenantId() =>
        _currentUser.TenantId
        ?? throw new InvalidOperationException("A tenant is required to manage vouchers.");

    private static void ValidateRequestEnvelope(VoucherRequest request)
    {
        if (!Enum.IsDefined(request.VoucherType))
        {
            throw new ValidationAppException("Choose a valid voucher type.");
        }

        if (!Enum.IsDefined(request.Status))
        {
            throw new ValidationAppException("Choose a valid voucher status.");
        }

        if (request.VoucherDate == default)
        {
            throw new ValidationAppException("Choose a voucher date.");
        }

        if (Clean(request.Reference) is { Length: > 100 })
        {
            throw new ValidationAppException("Reference cannot exceed 100 characters.");
        }

        if (Clean(request.Notes) is { Length: > 2000 })
        {
            throw new ValidationAppException("Notes cannot exceed 2000 characters.");
        }
    }

    private async Task<List<PreparedVoucherLine>> PrepareLinesAsync(
        Guid tenantId,
        IReadOnlyList<VoucherLineRequest>? lines,
        CancellationToken cancellationToken)
    {
        if (lines is null || lines.Count < 2)
        {
            throw new ValidationAppException("Add at least two voucher lines.");
        }

        if (lines.Count > 100)
        {
            throw new ValidationAppException("A voucher can contain at most 100 lines.");
        }

        var accountIds = lines.Select(line => line.AccountId).Distinct().ToList();
        if (accountIds.Any(id => id == Guid.Empty))
        {
            throw new ValidationAppException("Choose a ledger account for every voucher line.");
        }

        var accounts = await _db.ChartOfAccounts
            .AsNoTracking()
            .Where(account => account.TenantId == tenantId && accountIds.Contains(account.Id))
            .ToDictionaryAsync(account => account.Id, cancellationToken);

        if (accounts.Count != accountIds.Count)
        {
            throw new ValidationAppException("Choose ledger accounts from your chart of accounts.");
        }

        if (accounts.Values.Any(account => !account.IsActive))
        {
            throw new ValidationAppException("Choose active ledger accounts for this voucher.");
        }

        var prepared = new List<PreparedVoucherLine>(lines.Count);
        decimal totalDebit = 0m;
        decimal totalCredit = 0m;

        for (var index = 0; index < lines.Count; index++)
        {
            var requestLine = lines[index];
            var debit = Round(requestLine.DebitAmount);
            var credit = Round(requestLine.CreditAmount);

            if (debit < 0m || credit < 0m)
            {
                throw new ValidationAppException("Debit and credit amounts cannot be negative.");
            }

            var hasDebit = debit > 0m;
            var hasCredit = credit > 0m;
            if (hasDebit == hasCredit)
            {
                throw new ValidationAppException(
                    "Each line must enter either a debit or a credit amount, not both or neither.");
            }

            var description = Clean(requestLine.Description);
            if (description is { Length: > 500 })
            {
                throw new ValidationAppException("Line descriptions cannot exceed 500 characters.");
            }

            prepared.Add(new PreparedVoucherLine(
                index + 1,
                requestLine.AccountId,
                description,
                debit,
                credit));

            totalDebit += debit;
            totalCredit += credit;
        }

        totalDebit = Round(totalDebit);
        totalCredit = Round(totalCredit);

        if (totalDebit <= 0m)
        {
            throw new ValidationAppException("Voucher total must be greater than zero.");
        }

        if (totalDebit != totalCredit)
        {
            throw new ValidationAppException("Total debits must equal total credits.");
        }

        return prepared;
    }

    private async Task<string> NextVoucherNumberAsync(
        Guid tenantId,
        int year,
        CancellationToken cancellationToken)
    {
        var prefix = $"VCH-{year}-";
        var numbers = await _db.Vouchers
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(voucher => voucher.TenantId == tenantId && voucher.VoucherNumber.StartsWith(prefix))
            .Select(voucher => voucher.VoucherNumber)
            .ToListAsync(cancellationToken);

        var next = 1;
        foreach (var number in numbers)
        {
            if (number.Length > prefix.Length &&
                int.TryParse(number[prefix.Length..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) &&
                parsed >= next)
            {
                next = parsed + 1;
            }
        }

        return $"{prefix}{next:0000}";
    }

    private async Task<Dictionary<Guid, ChartOfAccount>> LoadAccountsAsync(
        Guid tenantId,
        IEnumerable<Guid> accountIds,
        CancellationToken cancellationToken)
    {
        var ids = accountIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var accounts = await _db.ChartOfAccounts
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(account => account.TenantId == tenantId && ids.Contains(account.Id))
            .ToListAsync(cancellationToken);

        return accounts.ToDictionary(account => account.Id);
    }

    private async Task<Dictionary<Guid, string>> LoadUserNamesAsync(
        IEnumerable<Guid?> userIds,
        CancellationToken cancellationToken)
    {
        var ids = userIds
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        if (ids.Count == 0)
        {
            return [];
        }

        var users = await _db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .Select(user => new { user.Id, user.DisplayName })
            .ToListAsync(cancellationToken);

        return users.ToDictionary(user => user.Id, user => user.DisplayName);
    }

    private static string? FindCreatorName(IReadOnlyDictionary<Guid, string> creators, Guid? creatorId) =>
        creatorId is Guid id &&
        creators.TryGetValue(id, out var name) &&
        !string.IsNullOrWhiteSpace(name)
            ? name
            : null;

    private static VoucherLine CreateLine(
        Guid tenantId,
        Guid voucherId,
        PreparedVoucherLine line,
        DateTime now,
        Guid? userId) =>
        new()
        {
            TenantId = tenantId,
            VoucherId = voucherId,
            Position = line.Position,
            AccountId = line.AccountId,
            Description = line.Description,
            DebitAmount = line.DebitAmount,
            CreditAmount = line.CreditAmount,
            CreationTime = now,
            CreatorId = userId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

    private static DateTime NormalizeDate(DateTime value) =>
        DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static decimal Round(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private sealed record PreparedVoucherLine(
        int Position,
        Guid AccountId,
        string? Description,
        decimal DebitAmount,
        decimal CreditAmount);
}
