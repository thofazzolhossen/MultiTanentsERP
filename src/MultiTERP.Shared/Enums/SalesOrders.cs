namespace MultiTERP.Shared.Enums;

/// <summary>Lifecycle of a sales order from draft to fully invoiced.</summary>
public enum SalesOrderStatus
{
    Draft = 0,
    Confirmed = 1,
    PartiallyInvoiced = 2,
    FullyInvoiced = 3,
    Cancelled = 4
}

public static class SalesOrderEnumExtensions
{
    public static string ToLabel(this SalesOrderStatus status) => status switch
    {
        SalesOrderStatus.Confirmed => "Confirmed",
        SalesOrderStatus.PartiallyInvoiced => "Partially invoiced",
        SalesOrderStatus.FullyInvoiced => "Fully invoiced",
        SalesOrderStatus.Cancelled => "Cancelled",
        _ => "Draft"
    };

    public static string ToTone(this SalesOrderStatus status) => status switch
    {
        SalesOrderStatus.Confirmed => "info",
        SalesOrderStatus.PartiallyInvoiced => "warning",
        SalesOrderStatus.FullyInvoiced => "success",
        SalesOrderStatus.Cancelled => "danger",
        _ => "muted"
    };
}
