using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface ISectionService
{
    Task<IReadOnlyList<SectionDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<SectionDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SectionDto> CreateAsync(SectionRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, SectionRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
