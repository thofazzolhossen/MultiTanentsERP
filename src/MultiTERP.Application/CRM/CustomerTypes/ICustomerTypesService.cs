namespace MultiTERP.Application.CRM;

public interface ICustomerTypesService
{
    Task<IReadOnlyList<CustomerTypesDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CustomerTypesDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CustomerTypesDto> CreateAsync(CustomerTypesRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, CustomerTypesRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
