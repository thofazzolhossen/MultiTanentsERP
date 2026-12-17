using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Administration.DTOs;
using MultiTERP.Application.Administration.Interfaces;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Administration.Entities;

namespace MultiTERP.Application.Administration.Services;

/// <summary>
/// Tenant-scoped delivery settings. Secrets are accepted as write-only input:
/// leaving a secret blank preserves the stored value, and the explicit clear
/// flag removes it. Responses only expose presence flags.
/// </summary>
public sealed class DeliverySettingsService : IDeliverySettingsService
{
    private const string DefaultEmailFromAddress = "no-reply@multiterp.local";
    private const string DefaultEmailFromName = "MultiTERP Sales";
    private const string DefaultApiVersion = "v20.0";

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public DeliverySettingsService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<DeliverySettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();
        var settings = await _db.DocumentDeliverySettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);

        return ToDto(settings);
    }

    public async Task<DeliverySettingsDto> SaveAsync(
        SaveDeliverySettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();
        var settings = await _db.DocumentDeliverySettings
            .FirstOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);

        var emailPassword = ResolveSecret(
            request.EmailPassword,
            request.ClearEmailPassword,
            settings?.EmailPassword);
        var whatsAppToken = ResolveSecret(
            request.WhatsAppAccessToken,
            request.ClearWhatsAppAccessToken,
            settings?.WhatsAppAccessToken);

        var errors = new List<string>();
        if (request.EmailEnabled &&
            !string.IsNullOrWhiteSpace(request.EmailUserName) &&
            string.IsNullOrWhiteSpace(emailPassword))
        {
            errors.Add("Enter the SMTP password (or clear the username) before enabling email delivery.");
        }

        if (request.WhatsAppEnabled && string.IsNullOrWhiteSpace(whatsAppToken))
        {
            errors.Add("Enter the WhatsApp access token before enabling WhatsApp delivery.");
        }

        if (errors.Count > 0)
        {
            throw new ValidationAppException(errors);
        }

        if (settings is null)
        {
            settings = new DocumentDeliverySettings
            {
                TenantId = tenantId,
                CreationTime = _clock.UtcNow,
                CreatorId = _currentUser.UserId
            };
            _db.DocumentDeliverySettings.Add(settings);
        }

        settings.EmailEnabled = request.EmailEnabled;
        settings.EmailHost = Clean(request.EmailHost);
        settings.EmailPort = request.EmailPort;
        settings.EmailUseSsl = request.EmailUseSsl;
        settings.EmailUserName = Clean(request.EmailUserName);
        settings.EmailPassword = emailPassword;
        settings.EmailFromAddress = string.IsNullOrWhiteSpace(request.EmailFromAddress)
            ? DefaultEmailFromAddress
            : Clean(request.EmailFromAddress);
        settings.EmailFromName = string.IsNullOrWhiteSpace(request.EmailFromName)
            ? DefaultEmailFromName
            : Clean(request.EmailFromName);

        settings.WhatsAppEnabled = request.WhatsAppEnabled;
        settings.WhatsAppPhoneNumberId = Clean(request.WhatsAppPhoneNumberId);
        settings.WhatsAppAccessToken = whatsAppToken;
        settings.WhatsAppApiVersion = string.IsNullOrWhiteSpace(request.WhatsAppApiVersion)
            ? DefaultApiVersion
            : Clean(request.WhatsAppApiVersion);

        settings.LastModificationTime = _clock.UtcNow;
        settings.LastModifierId = _currentUser.UserId;
        settings.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);

        return ToDto(settings);
    }

    private Guid RequireTenant() =>
        _currentUser.TenantId
        ?? throw new ForbiddenException("Delivery settings are available to tenant users only.");

    private static string? ResolveSecret(string? incoming, bool clear, string? existing)
    {
        if (clear)
        {
            return null;
        }

        // Blank input keeps the saved secret so the UI never has to echo it.
        return string.IsNullOrWhiteSpace(incoming) ? existing : incoming;
    }

    private static string Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();

    private static DeliverySettingsDto ToDto(DocumentDeliverySettings? settings) =>
        settings is null
            ? new DeliverySettingsDto(
                EmailEnabled: false,
                EmailHost: string.Empty,
                EmailPort: 587,
                EmailUseSsl: true,
                EmailUserName: string.Empty,
                HasEmailPassword: false,
                EmailFromAddress: DefaultEmailFromAddress,
                EmailFromName: DefaultEmailFromName,
                WhatsAppEnabled: false,
                WhatsAppPhoneNumberId: string.Empty,
                HasWhatsAppAccessToken: false,
                WhatsAppApiVersion: DefaultApiVersion,
                LastModifiedAt: null)
            : new DeliverySettingsDto(
                EmailEnabled: settings.EmailEnabled,
                EmailHost: settings.EmailHost,
                EmailPort: settings.EmailPort,
                EmailUseSsl: settings.EmailUseSsl,
                EmailUserName: settings.EmailUserName,
                HasEmailPassword: !string.IsNullOrWhiteSpace(settings.EmailPassword),
                EmailFromAddress: string.IsNullOrWhiteSpace(settings.EmailFromAddress)
                    ? DefaultEmailFromAddress
                    : settings.EmailFromAddress,
                EmailFromName: string.IsNullOrWhiteSpace(settings.EmailFromName)
                    ? DefaultEmailFromName
                    : settings.EmailFromName,
                WhatsAppEnabled: settings.WhatsAppEnabled,
                WhatsAppPhoneNumberId: settings.WhatsAppPhoneNumberId,
                HasWhatsAppAccessToken: !string.IsNullOrWhiteSpace(settings.WhatsAppAccessToken),
                WhatsAppApiVersion: string.IsNullOrWhiteSpace(settings.WhatsAppApiVersion)
                    ? DefaultApiVersion
                    : settings.WhatsAppApiVersion,
                LastModifiedAt: settings.LastModificationTime);
}
