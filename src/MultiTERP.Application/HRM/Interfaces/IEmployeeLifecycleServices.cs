using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IEmployeeTransferService
{
    Task<IReadOnlyList<EmployeeTransferDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<EmployeeTransferDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeMovementLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeTransferDto> CreateAsync(EmployeeTransferRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeeTransferRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IEmployeePromotionService
{
    Task<IReadOnlyList<EmployeePromotionDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<EmployeePromotionDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeMovementLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeePromotionDto> CreateAsync(EmployeePromotionRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeePromotionRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IEmployeeTerminationService
{
    Task<IReadOnlyList<EmployeeTerminationDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<EmployeeTerminationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeMovementLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeTerminationDto> CreateAsync(EmployeeTerminationRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeeTerminationRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IEmployeeNomineeService
{
    Task<IReadOnlyList<EmployeeNomineeDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<EmployeeNomineeDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeMovementLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeNomineeDto> CreateAsync(EmployeeNomineeRequest request, string? photoPath, CancellationToken cancellationToken = default);
    Task<string?> UpdateAsync(Guid id, EmployeeNomineeRequest request, string? newPhotoPath, CancellationToken cancellationToken = default);
    Task<string?> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
