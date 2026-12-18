namespace MultiTERP.Shared.Enums;

/// <summary>Accounting classification of a voucher entry.</summary>
public enum VoucherType
{
    Journal = 1,
    Payment = 2,
    Receipt = 3,
    Contra = 4
}

/// <summary>Lifecycle of a voucher. Posted vouchers are locked against changes.</summary>
public enum VoucherStatus
{
    Draft = 0,
    Posted = 1
}

public static class VoucherEnumExtensions
{
    public static string ToLabel(this VoucherType type) => type switch
    {
        VoucherType.Journal => "Journal",
        VoucherType.Payment => "Payment",
        VoucherType.Receipt => "Receipt",
        VoucherType.Contra => "Contra",
        _ => type.ToString()
    };

    public static string ToLabel(this VoucherStatus status) =>
        status == VoucherStatus.Posted ? "Posted" : "Draft";

    public static string ToTone(this VoucherStatus status) =>
        status == VoucherStatus.Posted ? "success" : "muted";
}
