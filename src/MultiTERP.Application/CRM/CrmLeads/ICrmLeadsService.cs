namespace MultiTERP.Application.CRM;

public interface ICrmLeadsService
{
    Task<IReadOnlyList<CrmLeadsDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CrmLeadsDto>> GetDealsAsync(CancellationToken cancellationToken = default);
    Task<CrmLeadsDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CrmLeadsOptionsDto> GetOptionsAsync(CancellationToken cancellationToken = default);
    Task<CrmLeadsDto> CreateAsync(CrmLeadsRequest request, CancellationToken cancellationToken = default);
    Task<CrmLeadsDto> ConvertToDealAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CrmLeadsDto> RevertDealAsync(Guid id, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, CrmLeadsRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
