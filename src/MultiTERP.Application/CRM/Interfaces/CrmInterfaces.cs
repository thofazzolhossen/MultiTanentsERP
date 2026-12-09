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
