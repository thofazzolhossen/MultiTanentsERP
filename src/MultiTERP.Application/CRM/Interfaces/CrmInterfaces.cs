using MultiTERP.Application.CRM.DTOs;

namespace MultiTERP.Application.CRM.Interfaces;

public interface ICustomerTypeService
{
    Task<IReadOnlyList<CustomerTypeDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CustomerTypeDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CustomerTypeDto> CreateAsync(CustomerTypeRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, CustomerTypeRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CustomerDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CustomerDto> CreateAsync(CustomerRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, CustomerRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeadService
{
    Task<IReadOnlyList<LeadDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LeadDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LeadDto> CreateAsync(LeadRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, LeadRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IOpportunityService
{
    Task<IReadOnlyList<OpportunityDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<OpportunityDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<OpportunityDto> CreateAsync(OpportunityRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, OpportunityRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
