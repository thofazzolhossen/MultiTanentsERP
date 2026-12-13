namespace MultiTERP.Application.CRM;

public interface ICrmFollowUpsService
{
    Task<CrmFollowUpsBoardDto> GetBoardAsync(CancellationToken cancellationToken = default);

    Task RescheduleAsync(
        Guid id,
        CrmFollowUpUpdateRequest request,
        CancellationToken cancellationToken = default);
}
