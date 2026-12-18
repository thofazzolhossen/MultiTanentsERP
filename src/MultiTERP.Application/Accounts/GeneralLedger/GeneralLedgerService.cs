using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

/// <summary>
/// Builds the general ledger report from posted voucher lines. Draft vouchers are
/// deliberately excluded because they have not been posted to the ledger yet.
/// </summary>
public sealed class GeneralLedgerService : IGeneralLedgerService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public GeneralLedgerService(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<GeneralLedgerPageDto> GetPageAsync(
        GeneralLedgerFilter filter,
        CancellationToken cancellationToken = default)
    {
        var report = await BuildReportAsync(filter, cancellationToken);
        return new GeneralLedgerPageDto(
            report.Summary,
            report.Accounts,
            report.Summary.SelectedAccountId,
            filter.FromDate?.Date,
            filter.ToDate?.Date);
    }

    public async Task<GeneralLedgerSummaryDto> GetSummaryAsync(
        GeneralLedgerFilter filter,
        CancellationToken cancellationToken = default)
    {
        var report = await BuildReportAsync(filter, cancellationToken);
        return report.Summary;
    }

    public async Task<IReadOnlyList<GeneralLedgerEntryDto>> GetEntriesAsync(
        GeneralLedgerFilter filter,
        CancellationToken cancellationToken = default)
    {
        var report = await BuildReportAsync(filter, cancellationToken);
        return report.Entries;
    }

    private async Task<GeneralLedgerReport> BuildReportAsync(
        GeneralLedgerFilter filter,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var normalizedAccountId = filter.AccountId == Guid.Empty ? null : filter.AccountId;
        var from = filter.FromDate?.Date;
        var to = filter.ToDate?.Date;

        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            throw new ValidationAppException("From date cannot be after to date.");
        }

        var accounts = await _db.ChartOfAccounts
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(account => account.TenantId == tenantId)
            .OrderBy(account => account.Code)
            .ThenBy(account => account.Name)
            .ToListAsync(cancellationToken);

        var accountMap = accounts.ToDictionary(account => account.Id);
        var accountOptions = accounts
            .Where(account => !account.IsDeleted)
            .Select(account => new VoucherAccountOptionDto(
                account.Id,
                account.Code,
                account.Name,
                account.AccountType,
                account.AccountType.ToDisplayName(),
                account.IsActive))
            .ToList();

        ChartOfAccount? selectedAccount = null;
        if (normalizedAccountId.HasValue)
        {
            accountMap.TryGetValue(normalizedAccountId.Value, out selectedAccount);
        }

        var voucherQuery = _db.Vouchers
            .AsNoTracking()
            .Where(voucher => voucher.TenantId == tenantId && voucher.Status == VoucherStatus.Posted);

        if (to.HasValue)
        {
            voucherQuery = voucherQuery.Where(voucher => voucher.VoucherDate <= to.Value);
        }

        var vouchers = await voucherQuery
            .Include(voucher => voucher.Lines)
            .OrderBy(voucher => voucher.VoucherDate)
            .ThenBy(voucher => voucher.VoucherNumber)
            .ToListAsync(cancellationToken);

        var rawEntries = new List<RawEntry>();
        foreach (var voucher in vouchers)
        {
            foreach (var line in voucher.Lines
                .Where(line => !line.IsDeleted)
                .OrderBy(line => line.Position)
                .ThenBy(line => line.Id))
            {
                rawEntries.Add(new RawEntry(
                    voucher.Id,
                    voucher.VoucherNumber,
                    voucher.VoucherType,
                    voucher.VoucherDate,
                    voucher.Reference,
                    line.Id,
                    line.AccountId,
                    line.Position,
                    line.Description,
                    Round(line.DebitAmount),
                    Round(line.CreditAmount)));
            }
        }

        rawEntries = rawEntries
            .OrderBy(entry => entry.VoucherDate)
            .ThenBy(entry => entry.VoucherNumber, StringComparer.Ordinal)
            .ThenBy(entry => entry.Position)
            .ToList();

        if (normalizedAccountId.HasValue)
        {
            if (selectedAccount is null)
            {
                return BuildEmptyReport(accountOptions, from, to);
            }

            return BuildAccountReport(
                selectedAccount,
                rawEntries,
                accountMap,
                accountOptions,
                from,
                to);
        }

        return BuildAllAccountsReport(rawEntries, accountMap, accountOptions, from, to);
    }

    private static GeneralLedgerReport BuildEmptyReport(
        IReadOnlyList<VoucherAccountOptionDto> accountOptions,
        DateTime? from,
        DateTime? to)
    {
        var range = FormatRange(from, to, withLeadingSpace: true);
        var summary = new GeneralLedgerSummaryDto(
            0,
            0,
            0,
            0m,
            0m,
            0m,
            0m,
            null,
            null,
            null,
            null,
            null,
            true,
            $"No posted ledger entries{range}. Post vouchers to move them into the general ledger.");

        return new GeneralLedgerReport(summary, [], accountOptions);
    }

    private static GeneralLedgerReport BuildAccountReport(
        ChartOfAccount account,
        List<RawEntry> entries,
        IReadOnlyDictionary<Guid, ChartOfAccount> accountMap,
        IReadOnlyList<VoucherAccountOptionDto> accountOptions,
        DateTime? from,
        DateTime? to)
    {
        var creditNormal = IsCreditNormal(account.AccountType);

        decimal Movement(RawEntry entry) =>
            creditNormal
                ? entry.CreditAmount - entry.DebitAmount
                : entry.DebitAmount - entry.CreditAmount;

        var accountEntries = entries
            .Where(entry => entry.AccountId == account.Id)
            .ToList();

        var openingBalance = from.HasValue
            ? Round(accountEntries
                .Where(entry => entry.VoucherDate.Date < from.Value)
                .Sum(Movement))
            : 0m;

        var periodEntries = accountEntries
            .Where(entry =>
                (!from.HasValue || entry.VoucherDate.Date >= from.Value) &&
                (!to.HasValue || entry.VoucherDate.Date <= to.Value))
            .ToList();

        var runningBalance = openingBalance;
        var mappedEntries = new List<GeneralLedgerEntryDto>(periodEntries.Count);

        foreach (var entry in periodEntries)
        {
            runningBalance = Round(runningBalance + Movement(entry));
            mappedEntries.Add(ToEntryDto(entry, accountMap, account.Id, runningBalance));
        }

        var totalDebit = Round(periodEntries.Sum(entry => entry.DebitAmount));
        var totalCredit = Round(periodEntries.Sum(entry => entry.CreditAmount));
        var voucherCount = periodEntries
            .Select(entry => entry.VoucherId)
            .Distinct()
            .Count();
        var normalBalance = account.AccountType.GetNormalBalance();
        var isBalanced = Round(totalDebit) == Round(totalCredit);

        var summary = new GeneralLedgerSummaryDto(
            periodEntries.Count,
            voucherCount,
            periodEntries.Count > 0 ? 1 : 0,
            totalDebit,
            totalCredit,
            openingBalance,
            runningBalance,
            account.Id,
            account.Code,
            account.Name,
            account.AccountType.ToDisplayName(),
            normalBalance,
            isBalanced,
            BuildAccountInsight(
                account,
                periodEntries.Count,
                totalDebit,
                totalCredit,
                openingBalance,
                runningBalance,
                from,
                to));

        return new GeneralLedgerReport(summary, mappedEntries, accountOptions);
    }

    private static GeneralLedgerReport BuildAllAccountsReport(
        List<RawEntry> entries,
        IReadOnlyDictionary<Guid, ChartOfAccount> accountMap,
        IReadOnlyList<VoucherAccountOptionDto> accountOptions,
        DateTime? from,
        DateTime? to)
    {
        var periodEntries = entries
            .Where(entry =>
                (!from.HasValue || entry.VoucherDate.Date >= from.Value) &&
                (!to.HasValue || entry.VoucherDate.Date <= to.Value))
            .ToList();

        var mappedEntries = periodEntries
            .Select(entry => ToEntryDto(entry, accountMap, null, null))
            .ToList();

        var totalDebit = Round(periodEntries.Sum(entry => entry.DebitAmount));
        var totalCredit = Round(periodEntries.Sum(entry => entry.CreditAmount));
        var voucherCount = periodEntries
            .Select(entry => entry.VoucherId)
            .Distinct()
            .Count();
        var accountCount = periodEntries
            .Select(entry => entry.AccountId)
            .Distinct()
            .Count();
        var isBalanced = Round(totalDebit) == Round(totalCredit);

        var summary = new GeneralLedgerSummaryDto(
            periodEntries.Count,
            voucherCount,
            accountCount,
            totalDebit,
            totalCredit,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            isBalanced,
            BuildLedgerInsight(periodEntries.Count, voucherCount, accountCount, totalDebit, totalCredit, isBalanced, from, to));

        return new GeneralLedgerReport(summary, mappedEntries, accountOptions);
    }

    private static GeneralLedgerEntryDto ToEntryDto(
        RawEntry entry,
        IReadOnlyDictionary<Guid, ChartOfAccount> accountMap,
        Guid? selectedAccountId,
        decimal? runningBalance)
    {
        accountMap.TryGetValue(entry.AccountId, out var account);
        var accountType = account?.AccountType ?? AccountType.Asset;

        return new GeneralLedgerEntryDto(
            entry.LineId,
            entry.VoucherId,
            entry.VoucherNumber,
            entry.VoucherType,
            entry.VoucherType.ToLabel(),
            VoucherStatus.Posted,
            VoucherStatus.Posted.ToLabel(),
            entry.VoucherDate,
            entry.Reference,
            entry.AccountId,
            account?.Code ?? string.Empty,
            account?.Name ?? "Unknown account",
            accountType,
            accountType.ToDisplayName(),
            entry.Description,
            entry.DebitAmount,
            entry.CreditAmount,
            selectedAccountId.HasValue ? runningBalance : null);
    }

    private static string BuildLedgerInsight(
        int entryCount,
        int voucherCount,
        int accountCount,
        decimal totalDebit,
        decimal totalCredit,
        bool isBalanced,
        DateTime? from,
        DateTime? to)
    {
        var range = FormatRange(from, to, withLeadingSpace: true);
        if (entryCount == 0)
        {
            return $"No posted ledger entries{range}. Post vouchers to move them into the general ledger.";
        }

        var balanceText = isBalanced
            ? "the ledger is balanced."
            : $"the ledger is out of balance by {Money(Math.Abs(totalDebit - totalCredit))}.";

        return $"{entryCount} posted {(entryCount == 1 ? "entry" : "entries")} across " +
               $"{voucherCount} {(voucherCount == 1 ? "voucher" : "vouchers")} and " +
               $"{accountCount} {(accountCount == 1 ? "account" : "accounts")}{range}. " +
               $"Total debits {Money(totalDebit)} and total credits {Money(totalCredit)}; {balanceText}";
    }

    private static string BuildAccountInsight(
        ChartOfAccount account,
        int entryCount,
        decimal totalDebit,
        decimal totalCredit,
        decimal openingBalance,
        decimal closingBalance,
        DateTime? from,
        DateTime? to)
    {
        var range = FormatRange(from, to, withLeadingSpace: true);
        if (entryCount == 0)
        {
            return $"{account.Code} - {account.Name} has no posted ledger entries{range}. " +
                   $"Opening balance {Money(openingBalance)} and closing balance {Money(closingBalance)}.";
        }

        return $"{account.Code} - {account.Name} has {entryCount} posted {(entryCount == 1 ? "entry" : "entries")}{range}: " +
               $"debits {Money(totalDebit)}, credits {Money(totalCredit)}, " +
               $"opening balance {Money(openingBalance)} and closing balance {Money(closingBalance)}.";
    }

    private static string FormatRange(DateTime? from, DateTime? to, bool withLeadingSpace)
    {
        string text;
        if (from.HasValue && to.HasValue)
        {
            text = $"from {from.Value:yyyy-MM-dd} to {to.Value:yyyy-MM-dd}";
        }
        else if (from.HasValue)
        {
            text = $"from {from.Value:yyyy-MM-dd}";
        }
        else if (to.HasValue)
        {
            text = $"to {to.Value:yyyy-MM-dd}";
        }
        else
        {
            return string.Empty;
        }

        return withLeadingSpace ? " " + text : text;
    }

    private static bool IsCreditNormal(AccountType accountType) =>
        accountType is AccountType.Liability or AccountType.Equity or AccountType.Revenue;

    private Guid RequireTenantId() =>
        _currentUser.TenantId
        ?? throw new InvalidOperationException("A tenant is required to view the general ledger.");

    private static string Money(decimal value) =>
        value.ToString("N2", CultureInfo.InvariantCulture);

    private static decimal Round(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private sealed record GeneralLedgerReport(
        GeneralLedgerSummaryDto Summary,
        IReadOnlyList<GeneralLedgerEntryDto> Entries,
        IReadOnlyList<VoucherAccountOptionDto> Accounts);

    private sealed record RawEntry(
        Guid VoucherId,
        string VoucherNumber,
        VoucherType VoucherType,
        DateTime VoucherDate,
        string? Reference,
        Guid LineId,
        Guid AccountId,
        int Position,
        string? Description,
        decimal DebitAmount,
        decimal CreditAmount);
}
