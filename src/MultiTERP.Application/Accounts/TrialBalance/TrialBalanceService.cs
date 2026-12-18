using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

/// <summary>
/// Builds the trial balance from posted voucher lines. Each account reports its
/// total debits and credits plus the resulting debit or credit balance.
/// </summary>
public sealed class TrialBalanceService : ITrialBalanceService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public TrialBalanceService(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<TrialBalancePageDto> GetPageAsync(
        TrialBalanceFilter filter,
        CancellationToken cancellationToken = default)
    {
        var report = await BuildReportAsync(filter, cancellationToken);
        return new TrialBalancePageDto(report.Summary, report.Rows, report.Summary.AsOfDate);
    }

    public async Task<TrialBalanceSummaryDto> GetSummaryAsync(
        TrialBalanceFilter filter,
        CancellationToken cancellationToken = default)
    {
        var report = await BuildReportAsync(filter, cancellationToken);
        return report.Summary;
    }

    public async Task<IReadOnlyList<TrialBalanceRowDto>> GetRowsAsync(
        TrialBalanceFilter filter,
        CancellationToken cancellationToken = default)
    {
        var report = await BuildReportAsync(filter, cancellationToken);
        return report.Rows;
    }

    private async Task<TrialBalanceReport> BuildReportAsync(
        TrialBalanceFilter filter,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var asOfDate = filter.AsOfDate?.Date;

        var voucherQuery = _db.Vouchers
            .AsNoTracking()
            .Where(voucher => voucher.TenantId == tenantId && voucher.Status == VoucherStatus.Posted);

        if (asOfDate.HasValue)
        {
            voucherQuery = voucherQuery.Where(voucher => voucher.VoucherDate <= asOfDate.Value);
        }

        var vouchers = await voucherQuery
            .Include(voucher => voucher.Lines)
            .ToListAsync(cancellationToken);

        var accounts = await _db.ChartOfAccounts
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(account => account.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var accountMap = accounts.ToDictionary(account => account.Id);
        var rawLines = vouchers
            .SelectMany(voucher => voucher.Lines
                .Where(line => !line.IsDeleted)
                .Select(line => new RawLine(
                    voucher.Id,
                    line.AccountId,
                    Round(line.DebitAmount),
                    Round(line.CreditAmount))))
            .ToList();

        var rows = rawLines
            .GroupBy(line => line.AccountId)
            .Select(group =>
            {
                accountMap.TryGetValue(group.Key, out var account);
                var accountType = account?.AccountType ?? AccountType.Asset;
                var totalDebit = Round(group.Sum(line => line.DebitAmount));
                var totalCredit = Round(group.Sum(line => line.CreditAmount));
                var balance = Round(totalDebit - totalCredit);

                return new TrialBalanceRowDto(
                    group.Key,
                    account?.Code ?? string.Empty,
                    account?.Name ?? "Unknown account",
                    accountType,
                    accountType.ToDisplayName(),
                    accountType.GetNormalBalance(),
                    totalDebit,
                    totalCredit,
                    balance > 0m ? balance : 0m,
                    balance < 0m ? -balance : 0m);
            })
            .Where(row => row.TotalDebit != 0m || row.TotalCredit != 0m)
            .OrderBy(row => row.AccountCode)
            .ThenBy(row => row.AccountName)
            .ToList();

        var totalDebit = Round(rows.Sum(row => row.TotalDebit));
        var totalCredit = Round(rows.Sum(row => row.TotalCredit));
        var totalDebitBalance = Round(rows.Sum(row => row.DebitBalance));
        var totalCreditBalance = Round(rows.Sum(row => row.CreditBalance));
        var difference = Round(totalDebitBalance - totalCreditBalance);
        var voucherCount = rawLines
            .Select(line => line.VoucherId)
            .Distinct()
            .Count();
        var isBalanced = difference == 0m && totalDebit == totalCredit;

        var summary = new TrialBalanceSummaryDto(
            rows.Count,
            voucherCount,
            totalDebit,
            totalCredit,
            totalDebitBalance,
            totalCreditBalance,
            difference,
            isBalanced,
            asOfDate,
            BuildInsight(rows.Count, voucherCount, totalDebitBalance, totalCreditBalance, difference, isBalanced, asOfDate));

        return new TrialBalanceReport(summary, rows);
    }

    private static string BuildInsight(
        int accountCount,
        int voucherCount,
        decimal totalDebitBalance,
        decimal totalCreditBalance,
        decimal difference,
        bool isBalanced,
        DateTime? asOfDate)
    {
        var range = asOfDate.HasValue ? $" as of {asOfDate.Value:yyyy-MM-dd}" : string.Empty;
        if (accountCount == 0)
        {
            return $"No posted ledger balances{range}. Post vouchers to populate the trial balance.";
        }

        var balanceText = isBalanced
            ? "the trial balance is balanced."
            : $"the trial balance is out of balance by {Money(Math.Abs(difference))}.";

        return $"{accountCount} {(accountCount == 1 ? "account" : "accounts")} with posted balances{range} " +
               $"across {voucherCount} {(voucherCount == 1 ? "voucher" : "vouchers")}. " +
               $"Total debit balances {Money(totalDebitBalance)} and total credit balances {Money(totalCreditBalance)}; " +
               balanceText;
    }

    private Guid RequireTenantId() =>
        _currentUser.TenantId
        ?? throw new InvalidOperationException("A tenant is required to view the trial balance.");

    private static string Money(decimal value) =>
        value.ToString("N2", CultureInfo.InvariantCulture);

    private static decimal Round(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private sealed record TrialBalanceReport(
        TrialBalanceSummaryDto Summary,
        IReadOnlyList<TrialBalanceRowDto> Rows);

    private sealed record RawLine(
        Guid VoucherId,
        Guid AccountId,
        decimal DebitAmount,
        decimal CreditAmount);
}
