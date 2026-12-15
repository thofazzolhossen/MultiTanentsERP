namespace MultiTERP.Application.CRM;

public interface IMonthlyTargetsService
{
    Task<MonthlyTargetsPageDto> GetPageAsync(CancellationToken cancellationToken = default);
    Task<MonthlyTargetSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MonthlyTargetDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<MonthlyTargetDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MonthlyTargetDto> CreateAsync(MonthlyTargetRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, MonthlyTargetRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> TargetExistsAsync(
        int year,
        int month,
        Guid assignedUserId,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);
    Task<bool> OwnerExistsAsync(Guid userId, CancellationToken cancellationToken = default);
}
