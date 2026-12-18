using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

public static class VoucherMappings
{
    public static VoucherDto ToDto(
        this Voucher voucher,
        IReadOnlyDictionary<Guid, ChartOfAccount> accounts,
        string? createdBy)
    {
        var lines = voucher.Lines
            .Where(line => !line.IsDeleted)
            .OrderBy(line => line.Position)
            .Select(line => line.ToDto(accounts))
            .ToList();

        return new VoucherDto(
            voucher.Id,
            voucher.VoucherNumber,
            voucher.VoucherType,
            voucher.VoucherType.ToLabel(),
            voucher.Status,
            voucher.Status.ToLabel(),
            voucher.VoucherDate,
            voucher.Reference,
            voucher.Notes,
            voucher.TotalDebit,
            voucher.TotalCredit,
            lines,
            voucher.CreationTime,
            voucher.LastModificationTime,
            createdBy);
    }

    public static VoucherLineDto ToDto(
        this VoucherLine line,
        IReadOnlyDictionary<Guid, ChartOfAccount> accounts)
    {
        accounts.TryGetValue(line.AccountId, out var account);

        return new VoucherLineDto(
            line.Id,
            line.Position,
            line.AccountId,
            account?.Code ?? string.Empty,
            account?.Name ?? "Unknown account",
            account?.AccountType ?? AccountType.Asset,
            line.Description,
            line.DebitAmount,
            line.CreditAmount);
    }

    public static VoucherListDto ToListDto(this Voucher voucher, int lineCount, string? createdBy) =>
        new(
            voucher.Id,
            voucher.VoucherNumber,
            voucher.VoucherType,
            voucher.VoucherType.ToLabel(),
            voucher.Status,
            voucher.Status.ToLabel(),
            voucher.VoucherDate,
            voucher.Reference,
            voucher.Notes,
            voucher.TotalDebit,
            voucher.TotalCredit,
            lineCount,
            voucher.CreationTime,
            createdBy);
}
