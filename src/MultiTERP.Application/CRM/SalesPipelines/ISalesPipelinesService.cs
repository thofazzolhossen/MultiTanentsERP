namespace MultiTERP.Application.CRM;

public interface ISalesPipelinesService
{
    Task<IReadOnlyList<SalesPipelinesDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<SalesPipelinesDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SalesPipelinesDto> CreateAsync(SalesPipelinesRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, SalesPipelinesRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
