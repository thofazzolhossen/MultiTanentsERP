using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.CRM;

/// <summary>One line item on a sales document.</summary>
public sealed record SalesDocumentItemDto(
    Guid Id,
    int Position,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal);

/// <summary>Full sales document used by the editor, PDF renderer and delivery service.</summary>
public sealed record SalesDocumentDto(
    Guid Id,
    SalesDocumentType DocumentType,
    string TypeLabel,
    string DocumentNumber,
    string Title,
    SalesDocumentStatus Status,
    string StatusLabel,
    string StatusTone,
    string CustomerName,
    string? CompanyName,
    string? CustomerEmail,
    string? CustomerPhone,
    string? CustomerAddress,
    Guid? LeadId,
    DateTime IssueDate,
    DateTime? ValidUntil,
    string Currency,
    string? Notes,
    string? Terms,
    decimal DiscountAmount,
    decimal TaxPercent,
    decimal Subtotal,
    decimal TaxAmount,
    decimal Total,
    DateTime? SentAt,
    SalesDocumentChannel? SentChannel,
    string? ChannelLabel,
    string? SentTo,
    string PreparedBy,
    DateTime CreationTime,
    IReadOnlyList<SalesDocumentItemDto> Items);

/// <summary>Grid row for a sales document.</summary>
public sealed record SalesDocumentListDto(
    Guid Id,
    SalesDocumentType DocumentType,
    string DocumentNumber,
    string Title,
    string CustomerName,
    string? CompanyName,
    string? CustomerEmail,
    string? CustomerPhone,
    SalesDocumentStatus Status,
    string StatusLabel,
    string StatusTone,
    DateTime IssueDate,
    DateTime? ValidUntil,
    string Currency,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxPercent,
    decimal TaxAmount,
    decimal Total,
    int ItemCount,
    DateTime? SentAt,
    string? ChannelLabel,
    string? SentTo,
    Guid? LeadId,
    DateTime CreationTime);

/// <summary>Hero metrics for the sales document workspace.</summary>
public sealed record SalesDocumentSummaryDto(
    int DocumentCount,
    int DraftCount,
    int SentCount,
    int AcceptedCount,
    int RejectedCount,
    int ExpiringSoonCount,
    decimal TotalValue,
    decimal SentValue,
    decimal AcceptedValue,
    string Insight);

/// <summary>A lead that can prefill a new document.</summary>
public sealed record SalesDocumentLeadOptionDto(
    Guid Id,
    string Name,
    string? CompanyName,
    string? Email,
    string? Phone,
    string? ServiceName,
    decimal EstimatedBudget);

/// <summary>A catalogue service offered as a quick-add line item.</summary>
public sealed record SalesDocumentServiceOptionDto(
    Guid Id,
    string Name,
    string? Description);

/// <summary>Everything the sales document page needs on first render.</summary>
public sealed record SalesDocumentsPageDto(
    SalesDocumentType DocumentType,
    string DocumentLabel,
    string NumberPrefix,
    SalesDocumentSummaryDto Summary,
    IReadOnlyList<SalesDocumentLeadOptionDto> Leads,
    IReadOnlyList<SalesDocumentServiceOptionDto> Services,
    DateTime DefaultIssueDate,
    DateTime DefaultValidUntil);

/// <summary>Rendered PDF ready to download or attach.</summary>
public sealed record SalesDocumentFileDto(
    string FileName,
    string ContentType,
    byte[] Content);

/// <summary>Outcome of an email or WhatsApp delivery attempt.</summary>
public sealed record SalesDocumentSendResultDto(
    bool Delivered,
    bool ManualAction,
    string Channel,
    string ChannelLabel,
    string Recipient,
    string Message,
    string? ShareUrl,
    string? OutboxFile);
