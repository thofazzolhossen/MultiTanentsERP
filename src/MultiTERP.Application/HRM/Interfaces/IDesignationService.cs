using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IDesignationService
{
    Task<IReadOnlyList<DesignationDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<DesignationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DesignationDto> CreateAsync(DesignationRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, DesignationRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
