namespace MultiTERP.Application.Accounts;

public interface IVoucherEntriesService
{
    Task<VoucherEntriesPageDto> GetPageAsync(CancellationToken cancellationToken = default);
    Task<VoucherSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VoucherAccountOptionDto>> GetAccountsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VoucherListDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<VoucherDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<VoucherDto> CreateAsync(VoucherRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, VoucherRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
