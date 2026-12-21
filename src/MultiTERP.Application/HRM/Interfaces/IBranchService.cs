using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IBranchService
{
    Task<IReadOnlyList<BranchDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<BranchDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<BranchDto> CreateAsync(BranchRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, BranchRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
