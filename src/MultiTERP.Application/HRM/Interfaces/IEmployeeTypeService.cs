using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IEmployeeTypeService
{
    Task<IReadOnlyList<EmployeeTypeDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<EmployeeTypeDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeTypeDto> CreateAsync(EmployeeTypeRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeeTypeRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
