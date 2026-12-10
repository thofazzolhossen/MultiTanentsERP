namespace MultiTERP.Application.CRM;

public interface ILeadSourcesService
{
    Task<IReadOnlyList<LeadSourcesDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LeadSourcesDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LeadSourcesDto> CreateAsync(LeadSourcesRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeadSourcesRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
