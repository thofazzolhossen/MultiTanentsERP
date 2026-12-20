namespace MultiTERP.Application.CRM;

public interface ICrmDashboardService
{
    /// <summary>Company-wide command-centre snapshot for administrators.</summary>
    Task<CrmDashboardDto> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Personal snapshot limited to leads assigned to one sales owner.</summary>
    Task<CrmDashboardDto> GetSalesExecutiveAsync(Guid userId, CancellationToken cancellationToken = default);
}
