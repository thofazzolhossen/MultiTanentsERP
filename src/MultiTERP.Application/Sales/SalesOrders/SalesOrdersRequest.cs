using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Sales;

public sealed class SalesOrderItemRequest
{
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
}

public sealed class SalesOrderRequest
{
    public Guid? QuotationId { get; set; }
    public Guid? LeadId { get; set; }
    public string Title { get; set; } = string.Empty;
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
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercent { get; set; }
    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Draft;
    public List<SalesOrderItemRequest> Items { get; set; } = [];
}

public sealed class SalesInvoiceLineRequest
{
    public Guid SalesOrderItemId { get; set; }
    public decimal Quantity { get; set; }
}

public sealed class CreateSalesInvoiceRequest
{
    /// <summary>"Partial" or "Full".</summary>
    public string Mode { get; set; } = "Partial";
    public DateTime IssueDate { get; set; }
    public DateTime? DueDate { get; set; }
    public string? Notes { get; set; }
    public List<SalesInvoiceLineRequest> Items { get; set; } = [];
}

public sealed class CustomerCollectionAllocationRequest
{
    public Guid SalesInvoiceId { get; set; }
    public decimal Amount { get; set; }
}

public sealed class CreateCustomerCollectionRequest
{
    public DateTime CollectionDate { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Reference { get; set; }
    public decimal Amount { get; set; }
    public string? Notes { get; set; }
    public List<CustomerCollectionAllocationRequest> Allocations { get; set; } = [];
}
