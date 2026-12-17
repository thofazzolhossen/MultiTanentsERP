namespace MultiTERP.Shared.Enums;

/// <summary>The commercial document flavour. Both share one storage and delivery engine.</summary>
public enum SalesDocumentType
{
    Proposal = 1,
    Quotation = 2
}

/// <summary>Lifecycle of a sales document from draft to customer decision.</summary>
public enum SalesDocumentStatus
{
    Draft = 0,
    Sent = 1,
    Accepted = 2,
    Rejected = 3
}

/// <summary>How a sales document leaves the workspace.</summary>
public enum SalesDocumentChannel
{
    Email = 1,
    WhatsApp = 2
}

public static class SalesDocumentEnumExtensions
{
    public static string ToLabel(this SalesDocumentType type) =>
        type == SalesDocumentType.Proposal ? "Proposal" : "Quotation";

    public static string ToPrefix(this SalesDocumentType type) =>
        type == SalesDocumentType.Proposal ? "PROP" : "QUOT";

    public static string ToLabel(this SalesDocumentStatus status) => status switch
    {
        SalesDocumentStatus.Draft => "Draft",
        SalesDocumentStatus.Sent => "Sent",
        SalesDocumentStatus.Accepted => "Accepted",
        SalesDocumentStatus.Rejected => "Rejected",
        _ => "Draft"
    };

    public static string ToTone(this SalesDocumentStatus status) => status switch
    {
        SalesDocumentStatus.Sent => "info",
        SalesDocumentStatus.Accepted => "success",
        SalesDocumentStatus.Rejected => "danger",
        _ => "muted"
    };

    public static string ToLabel(this SalesDocumentChannel channel) => channel switch
    {
        SalesDocumentChannel.WhatsApp => "WhatsApp",
        _ => "Email"
    };
}
