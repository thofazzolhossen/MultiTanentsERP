using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.CRM;

public sealed class SalesDocumentItemRequest
{
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
}

public sealed class SalesDocumentRequest
{
    public string Title { get; set; } = string.Empty;
    public Guid? LeadId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerAddress { get; set; }
    public DateTime IssueDate { get; set; }
    public DateTime? ValidUntil { get; set; }
    public string Currency { get; set; } = "USD";
    public string? Notes { get; set; }
    public string? Terms { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercent { get; set; }
    public SalesDocumentStatus Status { get; set; } = SalesDocumentStatus.Draft;
    public List<SalesDocumentItemRequest> Items { get; set; } = [];
}

public sealed class SendSalesDocumentRequest
{
    /// <summary>"Email" or "WhatsApp".</summary>
    public string Channel { get; set; } = "Email";
    public string? Recipient { get; set; }
    public string? Message { get; set; }
}
