using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Automation.Entities;

namespace MultiTERP.Application.Automation;

public sealed class AutomationSheetService : IAutomationSheetService
{
    private const int MaxEvents = 300;

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public AutomationSheetService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<AutomationSheetSettingsDto> GetSettingsAsync(
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();
        var connection = await _db.AutomationSheetConnections
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);

        return ToDto(connection);
    }

    public async Task<AutomationSheetSettingsDto> SaveSettingsAsync(
        AutomationSheetSettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();
        var connection = await _db.AutomationSheetConnections
            .FirstOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);

        if (connection is null)
        {
            connection = new AutomationSheetConnection
            {
                TenantId = tenantId,
                CreationTime = _clock.UtcNow,
                CreatorId = _currentUser.UserId
            };
            _db.AutomationSheetConnections.Add(connection);
        }

        connection.SheetName = request.SheetName.Trim();
        connection.SpreadsheetUrl = string.IsNullOrWhiteSpace(request.SpreadsheetUrl)
            ? null
            : request.SpreadsheetUrl.Trim();
        connection.LeadTabName = request.LeadTabName.Trim();
        connection.PublicBaseUrl = string.IsNullOrWhiteSpace(request.PublicBaseUrl)
            ? null
            : request.PublicBaseUrl.Trim().TrimEnd('/');
        connection.IsEnabled = request.IsEnabled;
        connection.LastModificationTime = _clock.UtcNow;
        connection.LastModifierId = _currentUser.UserId;
        connection.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);

        return ToDto(connection);
    }

    public async Task<AutomationSheetKeyDto> GenerateKeyAsync(
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();
        var connection = await _db.AutomationSheetConnections
            .FirstOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);

        if (connection is null)
        {
            connection = new AutomationSheetConnection
            {
                TenantId = tenantId,
                CreationTime = _clock.UtcNow,
                CreatorId = _currentUser.UserId
            };
            _db.AutomationSheetConnections.Add(connection);
        }

        var token = AutomationSheetKey.Create();
        var now = _clock.UtcNow;

        connection.ApiKeyHash = AutomationSheetKey.Hash(token);
        connection.ApiKeyPrefix = AutomationSheetKey.ShortPrefix(token);
        connection.ApiKeyCreatedAtUtc = now;
        connection.LastModificationTime = now;
        connection.LastModifierId = _currentUser.UserId;
        connection.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);

        return new AutomationSheetKeyDto(token, connection.ApiKeyPrefix!, now);
    }

    public async Task<IReadOnlyList<AutomationSheetEventDto>> GetEventsAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();
        var limit = Math.Clamp(take, 1, MaxEvents);

        var rows = await _db.AutomationSheetEvents
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.ReceivedAtUtc)
            .Take(limit)
            .Select(x => new AutomationSheetEventDto(
                x.Id,
                x.ReceivedAtUtc,
                x.RowNumber,
                x.LeadName,
                x.LeadEmail,
                x.Status,
                x.Message,
                x.LeadId))
            .ToListAsync(cancellationToken);

        return rows
            .Select(x => x with { ReceivedAtUtc = ToUtc(x.ReceivedAtUtc) })
            .ToList();
    }

    private Guid RequireTenant() =>
        _currentUser.TenantId
        ?? throw new ForbiddenException("Google Sheets automation is available to tenant users only.");

    private static AutomationSheetSettingsDto ToDto(AutomationSheetConnection? connection) =>
        connection is null
            ? new AutomationSheetSettingsDto(
                "Google Sheet leads", null, "Leads", null, true,
                false, null, null, null, null, 0, 0)
            : new AutomationSheetSettingsDto(
                connection.SheetName,
                connection.SpreadsheetUrl,
                connection.LeadTabName,
                connection.PublicBaseUrl,
                connection.IsEnabled,
                !string.IsNullOrWhiteSpace(connection.ApiKeyHash),
                connection.ApiKeyPrefix,
                ToUtc(connection.ApiKeyCreatedAtUtc),
                ToUtc(connection.LastEventAtUtc),
                ToUtc(connection.LastLeadAtUtc),
                connection.TotalEvents,
                connection.TotalLeads);

    private static DateTime ToUtc(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static DateTime? ToUtc(DateTime? value) =>
        value.HasValue ? ToUtc(value.Value) : null;
}
