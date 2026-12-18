namespace MultiTERP.Application.Accounts;

public interface IChartOfAccountsService
{
    Task<IReadOnlyList<ChartOfAccountDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ChartOfAccountDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ChartOfAccountDto> CreateAsync(ChartOfAccountRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, ChartOfAccountRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
