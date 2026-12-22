using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IEmployeeInformationService
{
    Task<IReadOnlyList<EmployeeInformationListDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<EmployeeInformationDetailDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeInformationLookupsDto> GetLookupsAsync(Guid? excludeEmployeeId = null, CancellationToken cancellationToken = default);
    Task<EmployeeInformationDetailDto> CreateAsync(EmployeeInformationRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeeInformationRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<string?> SetPhotoAsync(Guid id, string? photoPath, CancellationToken cancellationToken = default);

    Task<EmployeeFileDto> AddFileAsync(Guid employeeId, EmployeeFileUploadData data, CancellationToken cancellationToken = default);
    Task<EmployeeFileDownloadDto?> GetFileAsync(Guid fileId, CancellationToken cancellationToken = default);
    Task DeleteFileAsync(Guid fileId, CancellationToken cancellationToken = default);
}
