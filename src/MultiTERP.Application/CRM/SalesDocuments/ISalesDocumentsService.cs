using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.CRM;

public interface ISalesDocumentsService
{
    Task<SalesDocumentsPageDto> GetPageAsync(SalesDocumentType type, CancellationToken cancellationToken = default);
    Task<SalesDocumentSummaryDto> GetSummaryAsync(SalesDocumentType type, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesDocumentListDto>> GetAllAsync(SalesDocumentType type, CancellationToken cancellationToken = default);
    Task<SalesDocumentDto?> GetAsync(SalesDocumentType type, Guid id, CancellationToken cancellationToken = default);
    Task<SalesDocumentDto> CreateAsync(SalesDocumentType type, SalesDocumentRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(SalesDocumentType type, Guid id, SalesDocumentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(SalesDocumentType type, Guid id, CancellationToken cancellationToken = default);
    Task<SalesDocumentFileDto> DownloadPdfAsync(SalesDocumentType type, Guid id, CancellationToken cancellationToken = default);
    Task<SalesDocumentSendResultDto> SendAsync(
        SalesDocumentType type,
        Guid id,
        SendSalesDocumentRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>Renders a sales document into a branded PDF.</summary>
public interface ISalesDocumentPdfRenderer
{
    byte[] Render(SalesDocumentDto document);
}

/// <summary>Delivers a rendered sales document by email or WhatsApp.</summary>
public interface ISalesDocumentDeliveryService
{
    Task<SalesDocumentSendResultDto> SendAsync(
        SalesDocumentDto document,
        SalesDocumentChannel channel,
        string recipient,
        string? message,
        byte[] pdf,
        CancellationToken cancellationToken = default);
}
