using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Sales;

/// <summary>One ordered line including how much quantity remains to be invoiced.</summary>
public sealed record SalesOrderItemDto(
    Guid Id,
    int Position,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    decimal InvoicedQuantity,
    decimal RemainingQuantity);

/// <summary>One billed line on a sales order invoice.</summary>
public sealed record SalesInvoiceItemDto(
    Guid Id,
    Guid SalesOrderItemId,
    int Position,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal);

/// <summary>An invoice raised against a sales order, either partial or full.</summary>
public sealed record SalesInvoiceDto(
    Guid Id,
    Guid SalesOrderId,
    string SalesOrderNumber,
    string SalesOrderTitle,
    string InvoiceNumber,
    string CustomerName,
    string? CompanyName,
    string? CustomerEmail,
    string? CustomerAddress,
    DateTime IssueDate,
    DateTime? DueDate,
    string Currency,
    string? Notes,
    bool IsFullInvoice,
    string TypeLabel,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxPercent,
    decimal TaxAmount,
    decimal Total,
    DateTime CreationTime,
    IReadOnlyList<SalesInvoiceItemDto> Items);

/// <summary>Grid row for a sales invoice.</summary>
public sealed record SalesInvoiceListDto(
    Guid Id,
    string InvoiceNumber,
    Guid SalesOrderId,
    string SalesOrderNumber,
    string SalesOrderTitle,
    string CustomerName,
    string? CompanyName,
    DateTime IssueDate,
    DateTime? DueDate,
    string Currency,
    bool IsFullInvoice,
    string TypeLabel,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxPercent,
    decimal TaxAmount,
    decimal Total,
    int ItemCount,
    DateTime CreationTime);

/// <summary>Hero metrics for the sales invoice workspace.</summary>
public sealed record SalesInvoiceSummaryDto(
    int InvoiceCount,
    int PartialInvoiceCount,
    int FullInvoiceCount,
    decimal TotalInvoiced,
    decimal FullInvoiceValue,
    decimal PartialInvoiceValue,
    decimal TotalTax,
    decimal TotalDiscount,
    string Insight);

/// <summary>A sales order that still has a quantity available to invoice.</summary>
public sealed record SalesInvoiceOrderOptionDto(
    Guid Id,
    string OrderNumber,
    string Title,
    string CustomerName,
    string? CompanyName,
    SalesOrderStatus Status,
    string StatusLabel,
    string StatusTone,
    string Currency,
    decimal Total,
    decimal InvoicedTotal,
    decimal RemainingAmount,
    int RemainingLineCount);

/// <summary>Everything the sales invoice page needs on first render.</summary>
public sealed record SalesInvoicesPageDto(
    SalesInvoiceSummaryDto Summary,
    IReadOnlyList<SalesInvoiceOrderOptionDto> EligibleOrders,
    DateTime DefaultIssueDate,
    DateTime DefaultDueDate);

/// <summary>Full sales order used by the editor and invoice workspace.</summary>
public sealed record SalesOrderDto(
    Guid Id,
    string OrderNumber,
    string Title,
    Guid? QuotationId,
    string? QuotationNumber,
    SalesOrderStatus Status,
    string StatusLabel,
    string StatusTone,
    Guid? LeadId,
    string CustomerName,
    string? CompanyName,
    string? CustomerEmail,
    string? CustomerPhone,
    string? CustomerAddress,
    DateTime IssueDate,
    DateTime? DeliveryDate,
    string Currency,
    string? Notes,
    string? Terms,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxPercent,
    decimal TaxAmount,
    decimal Total,
    decimal InvoicedSubtotal,
    decimal InvoicedDiscountAmount,
    decimal InvoicedTaxAmount,
    decimal InvoicedTotal,
    decimal RemainingAmount,
    string PreparedBy,
    DateTime CreationTime,
    IReadOnlyList<SalesOrderItemDto> Items,
    IReadOnlyList<SalesInvoiceDto> Invoices);

/// <summary>Grid row for a sales order.</summary>
public sealed record SalesOrderListDto(
    Guid Id,
    string OrderNumber,
    string Title,
    Guid? QuotationId,
    string? QuotationNumber,
    string CustomerName,
    string? CompanyName,
    SalesOrderStatus Status,
    string StatusLabel,
    string StatusTone,
    DateTime IssueDate,
    DateTime? DeliveryDate,
    string Currency,
    decimal Subtotal,
    decimal Total,
    decimal InvoicedTotal,
    decimal RemainingAmount,
    int InvoiceCount,
    DateTime CreationTime);

/// <summary>Hero metrics for the sales order workspace.</summary>
public sealed record SalesOrderSummaryDto(
    int OrderCount,
    int DraftCount,
    int ConfirmedCount,
    int PartiallyInvoicedCount,
    int FullyInvoicedCount,
    int CancelledCount,
    decimal TotalValue,
    decimal InvoicedValue,
    decimal RemainingValue,
    string Insight);

/// <summary>Line item snapshot offered when creating an order from a quotation.</summary>
public sealed record SalesOrderQuotationItemOptionDto(
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal);

/// <summary>A quotation the order editor can prefill from.</summary>
public sealed record SalesOrderQuotationOptionDto(
    Guid Id,
    string DocumentNumber,
    string Title,
    string CustomerName,
    string? CompanyName,
    string? CustomerEmail,
    string? CustomerPhone,
    string? CustomerAddress,
    Guid? LeadId,
    DateTime IssueDate,
    string Currency,
    string? Notes,
    string? Terms,
    decimal DiscountAmount,
    decimal TaxPercent,
    decimal Subtotal,
    decimal TaxAmount,
    decimal Total,
    int OrderCount,
    IReadOnlyList<SalesOrderQuotationItemOptionDto> Items);

/// <summary>A catalogue service offered as a quick-add order line.</summary>
public sealed record SalesOrderServiceOptionDto(
    Guid Id,
    string Name,
    string? Description);

/// <summary>Everything the sales order page needs on first render.</summary>
public sealed record SalesOrdersPageDto(
    SalesOrderSummaryDto Summary,
    IReadOnlyList<SalesOrderQuotationOptionDto> Quotations,
    IReadOnlyList<SalesOrderServiceOptionDto> Services,
    DateTime DefaultIssueDate,
    DateTime DefaultDeliveryDate,
    DateTime DefaultDueDate);
