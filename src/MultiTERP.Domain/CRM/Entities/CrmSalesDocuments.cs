using MultiTERP.Domain.Common;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Domain.CRM.Entities;

/// <summary>
/// A customer-facing proposal or quotation. Both document types share this
/// table and lifecycle so numbering, PDF rendering and delivery are identical.
/// </summary>
public sealed class CrmSalesDocuments : AuditableEntity
{
    public Guid? TenantId { get; set; }

    public SalesDocumentType DocumentType { get; set; } = SalesDocumentType.Quotation;
    public string DocumentNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public SalesDocumentStatus Status { get; set; } = SalesDocumentStatus.Draft;

    public string CustomerName { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerAddress { get; set; }

    /// <summary>Optional link back to the CRM lead this document was raised for.</summary>
    public Guid? LeadId { get; set; }

    public DateTime IssueDate { get; set; }
    public DateTime? ValidUntil { get; set; }
    public string Currency { get; set; } = "USD";

    public string? Notes { get; set; }
    public string? Terms { get; set; }

    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercent { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }

    public DateTime? SentAt { get; set; }
    public SalesDocumentChannel? SentChannel { get; set; }
    public string? SentTo { get; set; }

    public List<CrmSalesDocumentItems> Items { get; set; } = [];
}

/// <summary>One priced line on a sales document.</summary>
public sealed class CrmSalesDocumentItems : AuditableEntity
{
    public Guid? TenantId { get; set; }
    public Guid SalesDocumentId { get; set; }

    public int Position { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}
