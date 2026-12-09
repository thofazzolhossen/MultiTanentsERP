using MultiTERP.Application.CRM.DTOs;

namespace MultiTERP.Application.CRM.Interfaces;

public interface ICustomerTypesService
{
    Task<IReadOnlyList<CustomerTypesDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CustomerTypesDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CustomerTypesDto> CreateAsync(CustomerTypesRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, CustomerTypesRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeadSourcesService
{
    Task<IReadOnlyList<LeadSourcesDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LeadSourcesDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LeadSourcesDto> CreateAsync(LeadSourcesRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeadSourcesRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
