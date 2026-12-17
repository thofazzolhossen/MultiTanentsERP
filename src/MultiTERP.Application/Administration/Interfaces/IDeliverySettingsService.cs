using MultiTERP.Application.Administration.DTOs;

namespace MultiTERP.Application.Administration.Interfaces;

/// <summary>
/// Reads and saves the current tenant's outbound delivery configuration
/// (SMTP email and WhatsApp Cloud API).
/// </summary>
public interface IDeliverySettingsService
{
    Task<DeliverySettingsDto> GetAsync(CancellationToken cancellationToken = default);

    Task<DeliverySettingsDto> SaveAsync(
        SaveDeliverySettingsRequest request,
        CancellationToken cancellationToken = default);
}
