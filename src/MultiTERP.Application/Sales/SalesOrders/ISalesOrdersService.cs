using MultiTERP.Application.CRM;

namespace MultiTERP.Application.Sales;

public interface ISalesOrdersService
{
    Task<SalesOrdersPageDto> GetPageAsync(CancellationToken cancellationToken = default);
    Task<SalesOrderSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesOrderListDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<SalesOrderDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SalesOrderDto> CreateAsync(SalesOrderRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, SalesOrderRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SalesInvoiceDto?> GetInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesInvoiceListDto>> GetAllInvoicesAsync(CancellationToken cancellationToken = default);
    Task<SalesInvoiceSummaryDto> GetInvoiceSummaryAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesInvoiceOrderOptionDto>> GetEligibleInvoiceOrdersAsync(
        CancellationToken cancellationToken = default);
    Task<SalesInvoicesPageDto> GetInvoicesPageAsync(CancellationToken cancellationToken = default);
    Task<SalesInvoiceDto> CreateInvoiceAsync(
        Guid salesOrderId,
        CreateSalesInvoiceRequest request,
        CancellationToken cancellationToken = default);
    Task DeleteInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default);
    Task<SalesDocumentFileDto> DownloadInvoicePdfAsync(
        Guid invoiceId,
        CancellationToken cancellationToken = default);
    Task<SalesDocumentSendResultDto> SendInvoiceAsync(
        Guid invoiceId,
        SendSalesDocumentRequest request,
        CancellationToken cancellationToken = default);

    Task<CustomerCollectionDto?> GetCustomerCollectionAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomerCollectionListDto>> GetAllCustomerCollectionsAsync(
        CancellationToken cancellationToken = default);

    Task<CustomerCollectionSummaryDto> GetCustomerCollectionSummaryAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomerCollectionInvoiceOptionDto>> GetEligibleCollectionInvoicesAsync(
        CancellationToken cancellationToken = default);

    Task<CustomerCollectionsPageDto> GetCustomerCollectionsPageAsync(
        CancellationToken cancellationToken = default);

    Task<CustomerCollectionDto> CreateCustomerCollectionAsync(
        CreateCustomerCollectionRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteCustomerCollectionAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
