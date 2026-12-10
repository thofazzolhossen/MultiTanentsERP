namespace MultiTERP.Application.CRM;

public interface ILeadStageHistoriesService
{
    Task<IReadOnlyList<LeadStageHistoriesDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeadStageHistoriesDto>> GetByLeadAsync(Guid leadId, CancellationToken cancellationToken = default);
    Task<LeadStageHistoriesDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LeadStageHistoriesOptionsDto> GetOptionsAsync(CancellationToken cancellationToken = default);
    Task<LeadStageHistoriesDto> CreateAsync(LeadStageHistoriesRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
