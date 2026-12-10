namespace MultiTERP.Application.CRM;

public interface ILeadStagesService
{
    Task<IReadOnlyList<LeadStagesDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LeadStagesDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LeadStagesDto> CreateAsync(LeadStagesRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeadStagesRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
