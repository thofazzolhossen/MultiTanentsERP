using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface ICompanySetupService
{
    Task<CompanySetupDto?> GetAsync(CancellationToken cancellationToken = default);
    Task<CompanySetupDto> CreateAsync(CompanySetupRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(CompanySetupRequest request, CancellationToken cancellationToken = default);
}
