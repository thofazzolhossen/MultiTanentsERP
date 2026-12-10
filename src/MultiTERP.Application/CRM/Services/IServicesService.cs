namespace MultiTERP.Application.CRM;

public interface IServicesService
{
    Task<IReadOnlyList<ServicesDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ServicesDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ServicesDto> CreateAsync(ServicesRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, ServicesRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
