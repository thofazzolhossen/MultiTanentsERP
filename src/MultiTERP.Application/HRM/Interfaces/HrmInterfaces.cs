using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IDepartmentService
{
    Task<IReadOnlyList<DepartmentDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<DepartmentDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DepartmentDto> CreateAsync(DepartmentRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, DepartmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<EmployeeDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeDto> CreateAsync(EmployeeRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeeRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
