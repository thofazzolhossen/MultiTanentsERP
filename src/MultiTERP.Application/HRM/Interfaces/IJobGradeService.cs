using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IJobGradeService
{
    Task<IReadOnlyList<JobGradeDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<JobGradeDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<JobGradeDto> CreateAsync(JobGradeRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, JobGradeRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
