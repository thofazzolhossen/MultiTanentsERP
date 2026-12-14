using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Automation.Entities;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.Automation;

/// <summary>
/// Secure ingress for Google Sheets. The Apps Script trigger posts one row;
/// this service authenticates the key, resolves lookup names inside the owning
/// tenant, rejects duplicates and writes the lead, its first stage history and
/// an append-only activity event in a single transaction.
/// </summary>
public sealed class AutomationSheetIngestService : IAutomationSheetIngestService
{
    private const int MaxPayloadLength = 4000;

    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly IValidator<AutomationLeadRequest> _validator;

    public AutomationSheetIngestService(
        IApplicationDbContext db,
        IDateTimeProvider clock,
        IValidator<AutomationLeadRequest> validator)
    {
        _db = db;
        _clock = clock;
        _validator = validator;
    }

    public async Task<AutomationSheetIngestResultDto> IngestLeadAsync(
        string? apiKey,
        AutomationLeadRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new AutomationSheetIngestResultDto(
                AutomationSheetIngestOutcome.Unauthorized,
                "Missing X-Automation-Key header.");
        }

        var keyHash = AutomationSheetKey.Hash(apiKey.Trim());
        var connection = await _db.AutomationSheetConnections
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.ApiKeyHash == keyHash && !x.IsDeleted, cancellationToken);

        if (connection is null || !AutomationSheetKey.Matches(apiKey.Trim(), connection.ApiKeyHash))
        {
            return new AutomationSheetIngestResultDto(
                AutomationSheetIngestOutcome.Unauthorized,
                "Invalid automation API key.");
        }

        if (connection.TenantId is not Guid tenantId)
        {
            return new AutomationSheetIngestResultDto(
                AutomationSheetIngestOutcome.Failed,
                "This automation channel is not attached to a tenant.");
        }

        if (!connection.IsEnabled)
        {
            return new AutomationSheetIngestResultDto(
                AutomationSheetIngestOutcome.Disabled,
                "This automation channel is disabled. Enable it on the Google Sheet page.");
        }

        var now = _clock.UtcNow;
        var rowNumber = request.RowNumber ?? 0;

        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var message = string.Join(
                " ",
                validation.Errors.Select(x => x.ErrorMessage).Distinct(StringComparer.Ordinal));

            return await RejectAsync(
                connection, tenantId, request, rowNumber, now, message, cancellationToken);
        }

        var lookups = await LoadLookupsAsync(tenantId, cancellationToken);
        var errors = new List<string>();

        var customerTypeId = Resolve(
            lookups.CustomerTypes, request.CustomerType, "Customer type", errors);
        var leadSourceId = Resolve(
            lookups.LeadSources, request.LeadSource, "Lead source", errors);
        var leadStageId = Resolve(
            lookups.LeadStages, request.LeadStage, "Lead stage", errors);
        var serviceId = Resolve(
            lookups.Services, request.Service, "Service", errors);

        Guid? assignedUserId = null;
        if (!string.IsNullOrWhiteSpace(request.AssignedTo))
        {
            var assignedKey = request.AssignedTo.Trim();
            if (lookups.Users.TryGetValue(assignedKey, out var userId))
            {
                assignedUserId = userId;
            }
            else
            {
                errors.Add($"Assigned user '{assignedKey}' was not found in this workspace.");
            }
        }

        if (errors.Count > 0)
        {
            return await RejectAsync(
                connection, tenantId, request, rowNumber, now,
                string.Join(" ", errors), cancellationToken);
        }

        var email = request.Email.Trim();
        var emailLower = email.ToLowerInvariant();

        var isDuplicate = await _db.CrmLeads
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                x => x.TenantId == tenantId &&
                     !x.IsDeleted &&
                     x.Email.ToLower() == emailLower,
                cancellationToken);

        if (isDuplicate)
        {
            return await RejectAsync(
                connection, tenantId, request, rowNumber, now,
                $"A lead with email '{email}' already exists.",
                cancellationToken,
                AutomationSheetEventStatus.Skipped);
        }

        var lead = new CrmLeads
        {
            TenantId = tenantId,
            Name = request.Name.Trim(),
            CompanyName = request.CompanyName.Trim(),
            Email = email,
            Phone = request.Phone.Trim(),
            EstimatedBudget = request.EstimatedBudget,
            ExpectedCloseDate = request.ExpectedCloseDate,
            NextFollowUpDate = request.NextFollowUpDate,
            Remarks = request.Remarks?.Trim(),
            CustomerTypeId = customerTypeId,
            LeadSourceId = leadSourceId,
            LeadStageId = leadStageId,
            ServiceId = serviceId,
            AssignedUserId = assignedUserId,
            ExternalId = request.ExternalId?.Trim(),
            ConvertedToDealTime = request.ConvertedToDealTime,
            IsConvertedToDeal = request.IsConvertedToDeal,
            CreationTime = now,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        _db.CrmLeads.Add(lead);
        _db.LeadStageHistories.Add(new LeadStageHistories
        {
            TenantId = tenantId,
            LeadId = lead.Id,
            NewStageId = lead.LeadStageId,
            Remarks = "Lead imported from Google Sheets.",
            CreationTime = now
        });

        _db.AutomationSheetEvents.Add(new AutomationSheetEvent
        {
            TenantId = tenantId,
            ReceivedAtUtc = now,
            EventType = "Lead",
            RowNumber = rowNumber,
            LeadName = Truncate(lead.Name, 128),
            LeadEmail = Truncate(lead.Email, 256),
            Status = AutomationSheetEventStatus.Imported,
            Message = "Lead imported from Google Sheets.",
            LeadId = lead.Id,
            Payload = Serialize(request),
            CreationTime = now
        });

        connection.TotalEvents++;
        connection.TotalLeads++;
        connection.LastEventAtUtc = now;
        connection.LastLeadAtUtc = now;
        connection.LastModificationTime = now;
        connection.LastModifierId = null;

        await _db.SaveChangesAsync(cancellationToken);

        return new AutomationSheetIngestResultDto(
            AutomationSheetIngestOutcome.Imported,
            "Lead imported into CRM.",
            lead.Id);
    }

    private async Task<AutomationSheetIngestResultDto> RejectAsync(
        AutomationSheetConnection connection,
        Guid tenantId,
        AutomationLeadRequest request,
        int rowNumber,
        DateTime now,
        string message,
        CancellationToken cancellationToken,
        string status = AutomationSheetEventStatus.Failed)
    {
        _db.AutomationSheetEvents.Add(new AutomationSheetEvent
        {
            TenantId = tenantId,
            ReceivedAtUtc = now,
            EventType = "Lead",
            RowNumber = rowNumber,
            LeadName = Truncate(request.Name, 128),
            LeadEmail = Truncate(request.Email, 256),
            Status = status,
            Message = Truncate(message, 1000),
            Payload = Serialize(request),
            CreationTime = now
        });

        connection.TotalEvents++;
        connection.LastEventAtUtc = now;
        connection.LastModificationTime = now;
        connection.LastModifierId = null;

        await _db.SaveChangesAsync(cancellationToken);

        return new AutomationSheetIngestResultDto(
            status == AutomationSheetEventStatus.Skipped
                ? AutomationSheetIngestOutcome.Skipped
                : AutomationSheetIngestOutcome.Invalid,
            message);
    }

    private async Task<Lookups> LoadLookupsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var customerTypes = await _db.CustomerTypes
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsDeleted)
            .Select(x => new LookupItem(x.Id, x.Name))
            .ToListAsync(cancellationToken);

        var leadSources = await _db.LeadSources
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsDeleted)
            .Select(x => new LookupItem(x.Id, x.Name))
            .ToListAsync(cancellationToken);

        var leadStages = await _db.LeadStages
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsDeleted)
            .Select(x => new LookupItem(x.Id, x.Name))
            .ToListAsync(cancellationToken);

        var services = await _db.Services
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsDeleted)
            .Select(x => new LookupItem(x.Id, x.Name))
            .ToListAsync(cancellationToken);

        var users = await _db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsDeleted && !x.IsHost && x.IsActive)
            .Select(x => new UserItem(x.Id, x.DisplayName, x.Email))
            .ToListAsync(cancellationToken);

        var userMap = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var user in users)
        {
            if (!string.IsNullOrWhiteSpace(user.DisplayName))
            {
                userMap.TryAdd(user.DisplayName.Trim(), user.Id);
            }

            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                userMap.TryAdd(user.Email.Trim(), user.Id);
            }
        }

        return new Lookups(
            ToMap(customerTypes),
            ToMap(leadSources),
            ToMap(leadStages),
            ToMap(services),
            userMap);
    }

    private static Dictionary<string, Guid> ToMap(IEnumerable<LookupItem> items)
    {
        var map = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            if (!string.IsNullOrWhiteSpace(item.Name))
            {
                map.TryAdd(item.Name.Trim(), item.Id);
            }
        }

        return map;
    }

    private static Guid Resolve(
        IReadOnlyDictionary<string, Guid> map,
        string? value,
        string label,
        List<string> errors)
    {
        var key = value?.Trim();
        if (!string.IsNullOrWhiteSpace(key) && map.TryGetValue(key, out var id))
        {
            return id;
        }

        errors.Add($"{label} '{key}' was not found in this workspace.");
        return Guid.Empty;
    }

    private static string? Serialize(AutomationLeadRequest request)
    {
        var json = JsonSerializer.Serialize(request);
        return json.Length <= MaxPayloadLength ? json : json[..MaxPayloadLength];
    }

    private static string? Truncate(string? value, int max) =>
        value is null ? null : (value.Length <= max ? value : value[..max]);

    private sealed record LookupItem(Guid Id, string Name);

    private sealed record UserItem(Guid Id, string DisplayName, string Email);

    private sealed record Lookups(
        IReadOnlyDictionary<string, Guid> CustomerTypes,
        IReadOnlyDictionary<string, Guid> LeadSources,
        IReadOnlyDictionary<string, Guid> LeadStages,
        IReadOnlyDictionary<string, Guid> Services,
        IReadOnlyDictionary<string, Guid> Users);
}
