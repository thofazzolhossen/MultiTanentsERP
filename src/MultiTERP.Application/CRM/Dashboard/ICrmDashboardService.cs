namespace MultiTERP.Application.CRM;

public interface ICrmDashboardService
{
    Task<CrmDashboardDto> GetAsync(CancellationToken cancellationToken = default);
}
