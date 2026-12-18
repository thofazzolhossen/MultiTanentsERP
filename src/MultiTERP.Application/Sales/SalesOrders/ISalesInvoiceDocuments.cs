using MultiTERP.Application.CRM;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Sales;

/// <summary>Renders a sales invoice into a branded PDF.</summary>
public interface ISalesInvoicePdfRenderer
{
    byte[] Render(SalesInvoiceDto invoice);
}

/// <summary>Delivers a rendered sales invoice by email or WhatsApp.</summary>
public interface ISalesInvoiceDeliveryService
{
    Task<SalesDocumentSendResultDto> SendAsync(
        SalesInvoiceDto invoice,
        SalesDocumentChannel channel,
        string recipient,
        string? message,
        byte[] pdf,
        CancellationToken cancellationToken = default);
}
