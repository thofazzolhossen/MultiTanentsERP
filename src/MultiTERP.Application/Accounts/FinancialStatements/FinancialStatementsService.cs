using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

/// <summary>
/// Builds the income statement for a period and the balance sheet as of a date
/// from posted voucher lines. Current earnings (revenue less expenses to date)
/// are rolled into balance sheet equity so assets equal liabilities plus equity.
/// </summary>
public sealed class FinancialStatementsService : IFinancialStatementsService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public FinancialStatementsService(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<FinancialStatementsPageDto> GetPageAsync(
        FinancialStatementFilter filter,
        CancellationToken cancellationToken = default)
    {
        var report = await BuildReportAsync(filter, cancellationToken);
        return new FinancialStatementsPageDto(
            report.Summary,
            report.IncomeStatement,
            report.BalanceSheet,
            report.Summary.FromDate,
            report.Summary.ToDate);
    }

    public async Task<FinancialStatementsSummaryDto> GetSummaryAsync(
        FinancialStatementFilter filter,
        CancellationToken cancellationToken = default)
    {
        var report = await BuildReportAsync(filter, cancellationToken);
        return report.Summary;
    }

    public async Task<IncomeStatementDto> GetIncomeStatementAsync(
        FinancialStatementFilter filter,
        CancellationToken cancellationToken = default)
    {
        var report = await BuildReportAsync(filter, cancellationToken);
        return report.IncomeStatement;
    }

    public async Task<BalanceSheetDto> GetBalanceSheetAsync(
        FinancialStatementFilter filter,
        CancellationToken cancellationToken = default)
    {
        var report = await BuildReportAsync(filter, cancellationToken);
        return report.BalanceSheet;
    }

    private async Task<FinancialStatementsReport> BuildReportAsync(
        FinancialStatementFilter filter,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var from = filter.FromDate?.Date;
        var to = filter.ToDate?.Date;

        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            throw new ValidationAppException("From date cannot be after to date.");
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
            .ToListAsync(cancellationToken);

        var accounts = await _db.ChartOfAccounts
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(account => account.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var accountMap = accounts.ToDictionary(account => account.Id);
        var lines = new List<LedgerLine>();
        foreach (var voucher in vouchers)
        {
            foreach (var line in voucher.Lines.Where(line => !line.IsDeleted))
            {
                lines.Add(new LedgerLine(
                    voucher.Id,
                    voucher.VoucherDate.Date,
                    line.AccountId,
                    Round(line.DebitAmount),
                    Round(line.CreditAmount)));
            }
        }

        var periodLines = lines
            .Where(line =>
                (!from.HasValue || line.VoucherDate >= from.Value) &&
                (!to.HasValue || line.VoucherDate <= to.Value))
            .ToList();

        var revenueLines = BuildStatementLines(periodLines, accountMap, AccountType.Revenue, creditNormal: true);
        var expenseLines = BuildStatementLines(periodLines, accountMap, AccountType.Expense, creditNormal: false);
        var totalRevenue = Round(revenueLines.Sum(line => line.Amount));
        var totalExpenses = Round(expenseLines.Sum(line => line.Amount));
        var netIncome = Round(totalRevenue - totalExpenses);
        var isProfit = netIncome >= 0m;
        var netIncomeLabel = isProfit ? "Net profit" : "Net loss";
        var periodVoucherCount = periodLines
            .Select(line => line.VoucherId)
            .Distinct()
            .Count();
        var incomeStatement = new IncomeStatementDto(
            from,
            to,
            revenueLines,
            expenseLines,
            totalRevenue,
            totalExpenses,
            netIncome,
            netIncomeLabel,
            isProfit,
            BuildIncomeInsight(
                revenueLines.Count + expenseLines.Count,
                totalRevenue,
                totalExpenses,
                netIncome,
                isProfit,
                from,
                to));

        var assetLines = BuildStatementLines(lines, accountMap, AccountType.Asset, creditNormal: false);
        var liabilityLines = BuildStatementLines(lines, accountMap, AccountType.Liability, creditNormal: true);
        var equityLines = BuildStatementLines(lines, accountMap, AccountType.Equity, creditNormal: true);
        var allTimeRevenue = BuildStatementLines(lines, accountMap, AccountType.Revenue, creditNormal: true);
        var allTimeExpenses = BuildStatementLines(lines, accountMap, AccountType.Expense, creditNormal: false);
        var currentEarnings = Round(
            allTimeRevenue.Sum(line => line.Amount) - allTimeExpenses.Sum(line => line.Amount));

        var totalAssets = Round(assetLines.Sum(line => line.Amount));
        var totalLiabilities = Round(liabilityLines.Sum(line => line.Amount));
        var totalEquity = Round(equityLines.Sum(line => line.Amount) + currentEarnings);
        var totalLiabilitiesAndEquity = Round(totalLiabilities + totalEquity);
        var difference = Round(totalAssets - totalLiabilitiesAndEquity);
        var isBalanced = difference == 0m;
        var postedVoucherCount = lines
            .Select(line => line.VoucherId)
            .Distinct()
            .Count();
        var balanceSheetLineCount = assetLines.Count + liabilityLines.Count + equityLines.Count;
        var balanceSheet = new BalanceSheetDto(
            to,
            assetLines,
            liabilityLines,
            equityLines,
            currentEarnings,
            totalAssets,
            totalLiabilities,
            totalEquity,
            totalLiabilitiesAndEquity,
            difference,
            isBalanced,
            BuildBalanceInsight(
                balanceSheetLineCount,
                postedVoucherCount,
                totalAssets,
                totalLiabilities,
                totalEquity,
                difference,
                isBalanced,
                to));

        var summary = new FinancialStatementsSummaryDto(
            from,
            to,
            revenueLines.Count,
            expenseLines.Count,
            assetLines.Count,
            liabilityLines.Count,
            equityLines.Count,
            periodVoucherCount,
            postedVoucherCount,
            totalRevenue,
            totalExpenses,
            netIncome,
            netIncomeLabel,
            isProfit,
            currentEarnings,
            totalAssets,
            totalLiabilities,
            totalEquity,
            totalLiabilitiesAndEquity,
            difference,
            isBalanced,
            BuildSummaryInsight(
                postedVoucherCount,
                netIncome,
                isProfit,
                totalAssets,
                totalLiabilitiesAndEquity,
                difference,
                isBalanced,
                from,
                to));

        return new FinancialStatementsReport(summary, incomeStatement, balanceSheet);
    }

    private static IReadOnlyList<FinancialStatementLineDto> BuildStatementLines(
        IReadOnlyList<LedgerLine> lines,
        IReadOnlyDictionary<Guid, ChartOfAccount> accountMap,
        AccountType accountType,
        bool creditNormal)
    {
        var result = new List<FinancialStatementLineDto>();

        var groups = lines
            .Where(line => accountMap.TryGetValue(line.AccountId, out var account) &&
                           account.AccountType == accountType)
            .GroupBy(line => line.AccountId);

        foreach (var group in groups)
        {
            var account = accountMap[group.Key];
            var debit = Round(group.Sum(line => line.DebitAmount));
            var credit = Round(group.Sum(line => line.CreditAmount));
            var amount = Round(creditNormal ? credit - debit : debit - credit);

            if (amount == 0m)
            {
                continue;
            }

            result.Add(new FinancialStatementLineDto(
                account.Id,
                account.Code,
                account.Name,
                account.AccountType,
                account.AccountType.ToDisplayName(),
                amount));
        }

        return result
            .OrderBy(line => line.AccountCode, StringComparer.OrdinalIgnoreCase)
            .ThenBy(line => line.AccountName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string BuildIncomeInsight(
        int lineCount,
        decimal totalRevenue,
        decimal totalExpenses,
        decimal netIncome,
        bool isProfit,
        DateTime? from,
        DateTime? to)
    {
        var period = FormatPeriod(from, to, withLeadingSpace: true);
        if (lineCount == 0)
        {
            return $"No posted revenue or expense activity{period}. Post vouchers to populate the income statement.";
        }

        var netText = FormatNetResult(netIncome, isProfit);
        return $"{lineCount} {(lineCount == 1 ? "account" : "accounts")} with revenue or expense activity{period}: " +
               $"revenue {Money(totalRevenue)}, expenses {Money(totalExpenses)} and {netText}.";
    }

    private static string BuildBalanceInsight(
        int lineCount,
        int voucherCount,
        decimal totalAssets,
        decimal totalLiabilities,
        decimal totalEquity,
        decimal difference,
        bool isBalanced,
        DateTime? to)
    {
        var asOf = to.HasValue ? $" as of {to.Value:yyyy-MM-dd}" : string.Empty;
        if (voucherCount == 0)
        {
            return $"No posted balances{asOf}. Post vouchers to populate the balance sheet.";
        }

        var balanceText = isBalanced
            ? "the balance sheet balances."
            : $"the balance sheet is out of balance by {Money(Math.Abs(difference))}.";
        return $"{lineCount} {(lineCount == 1 ? "account" : "accounts")} with posted balances{asOf} " +
               $"across {voucherCount} {(voucherCount == 1 ? "voucher" : "vouchers")}: " +
               $"assets {Money(totalAssets)}, liabilities {Money(totalLiabilities)} and equity {Money(totalEquity)}; {balanceText}";
    }

    private static string BuildSummaryInsight(
        int postedVoucherCount,
        decimal netIncome,
        bool isProfit,
        decimal totalAssets,
        decimal totalLiabilitiesAndEquity,
        decimal difference,
        bool isBalanced,
        DateTime? from,
        DateTime? to)
    {
        var period = FormatPeriod(from, to, withLeadingSpace: true);
        if (postedVoucherCount == 0)
        {
            return $"No posted vouchers{period}. Post vouchers to populate the financial statements.";
        }

        var asOf = to.HasValue ? $" as of {to.Value:yyyy-MM-dd}" : string.Empty;
        var balanceText = isBalanced
            ? "the balance sheet balances."
            : $"the balance sheet is out of balance by {Money(Math.Abs(difference))}.";
        return $"Income statement{period} and balance sheet{asOf}: " +
               $"{FormatNetResult(netIncome, isProfit)}, total assets {Money(totalAssets)}, " +
               $"liabilities plus equity {Money(totalLiabilitiesAndEquity)}; {balanceText}";
    }

    private static string FormatNetResult(decimal netIncome, bool isProfit) =>
        isProfit
            ? $"net profit {Money(netIncome)}"
            : $"net loss {Money(Math.Abs(netIncome))}";

    private static string FormatPeriod(DateTime? from, DateTime? to, bool withLeadingSpace)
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
            text = $"through {to.Value:yyyy-MM-dd}";
        }
        else
        {
            return string.Empty;
        }

        return withLeadingSpace ? " " + text : text;
    }

    private Guid RequireTenantId() =>
        _currentUser.TenantId
        ?? throw new InvalidOperationException("A tenant is required to view the financial statements.");

    private static string Money(decimal value) =>
        value.ToString("N2", CultureInfo.InvariantCulture);

    private static decimal Round(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private sealed record FinancialStatementsReport(
        FinancialStatementsSummaryDto Summary,
        IncomeStatementDto IncomeStatement,
        BalanceSheetDto BalanceSheet);

    private sealed record LedgerLine(
        Guid VoucherId,
        DateTime VoucherDate,
        Guid AccountId,
        decimal DebitAmount,
        decimal CreditAmount);
}
