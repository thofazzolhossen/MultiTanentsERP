using MultiTERP.Domain.Common;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Domain.Sales.Entities;

/// <summary>
/// A committed customer order. Multiple orders may be raised from the same
/// quotation, and each order can be invoiced partially several times or in full.
/// </summary>
public sealed class SalesOrders : AuditableEntity
{
    public Guid? TenantId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;
    public Guid? QuotationId { get; set; }
    public string? QuotationNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Draft;

    public Guid? LeadId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerAddress { get; set; }

    public DateTime IssueDate { get; set; }
    public DateTime? DeliveryDate { get; set; }
    public string Currency { get; set; } = "USD";

    public string? Notes { get; set; }
    public string? Terms { get; set; }

    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercent { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }

    public decimal InvoicedSubtotal { get; set; }
    public decimal InvoicedDiscountAmount { get; set; }
    public decimal InvoicedTaxAmount { get; set; }
    public decimal InvoicedTotal { get; set; }

    public List<SalesOrderItems> Items { get; set; } = [];
    public List<SalesInvoices> Invoices { get; set; } = [];
}

/// <summary>One ordered line, including how much of it has already been invoiced.</summary>
public sealed class SalesOrderItems : AuditableEntity
{
    public Guid? TenantId { get; set; }
    public Guid SalesOrderId { get; set; }

    public int Position { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }

    public decimal InvoicedQuantity { get; set; }
    public decimal InvoicedAmount { get; set; }
}

/// <summary>An invoice raised against a sales order. Either a partial or full invoice.</summary>
public sealed class SalesInvoices : AuditableEntity
{
    public Guid? TenantId { get; set; }
    public Guid SalesOrderId { get; set; }

    public string InvoiceNumber { get; set; } = string.Empty;
    public string SalesOrderNumber { get; set; } = string.Empty;
    public DateTime IssueDate { get; set; }
    public DateTime? DueDate { get; set; }
    public string Currency { get; set; } = "USD";
    public string? Notes { get; set; }
    public bool IsFullInvoice { get; set; }

    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercent { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }

    public List<SalesInvoiceItems> Items { get; set; } = [];
}

/// <summary>One billed quantity on an invoice, linked back to the ordered line.</summary>
public sealed class SalesInvoiceItems : AuditableEntity
{
    public Guid? TenantId { get; set; }
    public Guid SalesInvoiceId { get; set; }
    public Guid SalesOrderItemId { get; set; }

    public int Position { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

/// <summary>
/// A customer payment or collection that is allocated across one or more
/// outstanding sales invoices.
/// </summary>
public sealed class CustomerCollections : AuditableEntity
{
    public Guid? TenantId { get; set; }

    public string CollectionNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerAddress { get; set; }

    public DateTime CollectionDate { get; set; }
    public string Currency { get; set; } = "USD";
    public string? PaymentMethod { get; set; }
    public string? Reference { get; set; }
    public decimal Amount { get; set; }
    public string? Notes { get; set; }

    public List<CustomerCollectionAllocations> Allocations { get; set; } = [];
}

/// <summary>Amount of a customer collection applied to a specific sales invoice.</summary>
public sealed class CustomerCollectionAllocations : AuditableEntity
{
    public Guid? TenantId { get; set; }
    public Guid CustomerCollectionId { get; set; }
    public Guid SalesInvoiceId { get; set; }
    public Guid SalesOrderId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public decimal AllocatedAmount { get; set; }
}
