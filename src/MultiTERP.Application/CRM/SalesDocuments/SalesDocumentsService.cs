using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.CRM.Entities;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.CRM;

/// <summary>
/// Shared engine behind CRM Proposals and Sales Quotations. Handles numbering,
/// line-item totals, tenant isolation, PDF rendering and delivery orchestration.
/// </summary>
public sealed class SalesDocumentsService : ISalesDocumentsService
{
    private static readonly Regex EmailPattern = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly ISalesDocumentPdfRenderer _renderer;
    private readonly ISalesDocumentDeliveryService _delivery;

    public SalesDocumentsService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        ISalesDocumentPdfRenderer renderer,
        ISalesDocumentDeliveryService delivery)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _renderer = renderer;
        _delivery = delivery;
    }

    public async Task<SalesDocumentsPageDto> GetPageAsync(
        SalesDocumentType type,
        CancellationToken cancellationToken = default)
    {
        var today = _clock.UtcNow.Date;
        var documents = await _db.CrmSalesDocuments
            .AsNoTracking()
            .Where(x => x.DocumentType == type)
            .ToListAsync(cancellationToken);

        var services = await _db.Services
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new SalesDocumentServiceOptionDto(x.Id, x.Name, x.Description))
            .ToListAsync(cancellationToken);

        var serviceNames = await _db.Services
            .AsNoTracking()
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(cancellationToken);

        var serviceLookup = serviceNames.ToDictionary(x => x.Id, x => x.Name);

        var leads = await _db.CrmLeads
            .AsNoTracking()
            .OrderByDescending(x => x.CreationTime)
            .Take(250)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.CompanyName,
                x.Email,
                x.Phone,
                x.ServiceId,
                x.EstimatedBudget
            })
            .ToListAsync(cancellationToken);

        var leadOptions = leads
            .Select(x => new SalesDocumentLeadOptionDto(
                x.Id,
                x.Name,
                x.CompanyName,
                x.Email,
                x.Phone,
                serviceLookup.GetValueOrDefault(x.ServiceId),
                x.EstimatedBudget))
            .ToList();

        return new SalesDocumentsPageDto(
            DocumentType: type,
            DocumentLabel: type.ToLabel(),
            NumberPrefix: type.ToPrefix(),
            Summary: BuildSummary(type, documents, today),
            Leads: leadOptions,
            Services: services,
            DefaultIssueDate: today,
            DefaultValidUntil: today.AddDays(14));
    }

    public async Task<SalesDocumentSummaryDto> GetSummaryAsync(
        SalesDocumentType type,
        CancellationToken cancellationToken = default)
    {
        var documents = await _db.CrmSalesDocuments
            .AsNoTracking()
            .Where(x => x.DocumentType == type)
            .ToListAsync(cancellationToken);

        return BuildSummary(type, documents, _clock.UtcNow.Date);
    }

    public async Task<IReadOnlyList<SalesDocumentListDto>> GetAllAsync(
        SalesDocumentType type,
        CancellationToken cancellationToken = default)
    {
        var documents = await _db.CrmSalesDocuments
            .AsNoTracking()
            .Include(x => x.Items)
            .Where(x => x.DocumentType == type)
            .OrderByDescending(x => x.IssueDate)
            .ThenByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        return documents.Select(MapList).ToList();
    }

    public async Task<SalesDocumentDto?> GetAsync(
        SalesDocumentType type,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.CrmSalesDocuments
            .AsNoTracking()
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id && x.DocumentType == type, cancellationToken);

        if (entity is null)
        {
            return null;
        }

        var preparedBy = await LoadPreparedByAsync(entity.CreatorId, cancellationToken);
        return Map(entity, preparedBy);
    }

    public async Task<SalesDocumentDto> CreateAsync(
        SalesDocumentType type,
        SalesDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureLeadExistsAsync(request.LeadId, cancellationToken);

        var now = _clock.UtcNow;
        var issueDate = NormalizeDate(request.IssueDate, now.Date);

        var entity = new CrmSalesDocuments
        {
            TenantId = _currentUser.TenantId,
            DocumentType = type,
            Status = SalesDocumentStatus.Draft,
            DocumentNumber = await NextDocumentNumberAsync(type, issueDate.Year, cancellationToken),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        ApplyFields(entity, request, issueDate);
        ApplyItemsAndTotals(entity, request, now);

        _db.CrmSalesDocuments.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        var preparedBy = await LoadPreparedByAsync(entity.CreatorId, cancellationToken);
        return Map(entity, preparedBy);
    }

    public async Task UpdateAsync(
        SalesDocumentType type,
        Guid id,
        SalesDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureLeadExistsAsync(request.LeadId, cancellationToken);

        var entity = await _db.CrmSalesDocuments
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id && x.DocumentType == type, cancellationToken)
            ?? throw new NotFoundException(nameof(CrmSalesDocuments), id);

        var now = _clock.UtcNow;
        var issueDate = NormalizeDate(request.IssueDate, now.Date);
        ApplyFields(entity, request, issueDate);

        if (request.Status is SalesDocumentStatus.Draft or SalesDocumentStatus.Sent
            or SalesDocumentStatus.Accepted or SalesDocumentStatus.Rejected)
        {
            entity.Status = request.Status;
        }

        var oldItems = entity.Items.ToList();
        foreach (var item in oldItems)
        {
            _db.CrmSalesDocumentItems.Remove(item);
        }

        var newItems = BuildItems(entity, request, now);
        foreach (var item in newItems)
        {
            _db.CrmSalesDocumentItems.Add(item);
        }

        entity.Items = newItems;
        ApplyTotals(entity, newItems, request);

        entity.LastModificationTime = now;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        SalesDocumentType type,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.CrmSalesDocuments
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id && x.DocumentType == type, cancellationToken)
            ?? throw new NotFoundException(nameof(CrmSalesDocuments), id);

        var now = _clock.UtcNow;
        entity.IsDeleted = true;
        entity.DeleterId = _currentUser.UserId;
        entity.DeletionTime = now;
        entity.LastModificationTime = now;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        foreach (var item in entity.Items)
        {
            item.IsDeleted = true;
            item.DeleterId = _currentUser.UserId;
            item.DeletionTime = now;
            item.LastModificationTime = now;
            item.LastModifierId = _currentUser.UserId;
            item.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<SalesDocumentFileDto> DownloadPdfAsync(
        SalesDocumentType type,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.CrmSalesDocuments
            .AsNoTracking()
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id && x.DocumentType == type, cancellationToken)
            ?? throw new NotFoundException(nameof(CrmSalesDocuments), id);

        var preparedBy = await LoadPreparedByAsync(entity.CreatorId, cancellationToken);
        var dto = Map(entity, preparedBy);
        var pdf = _renderer.Render(dto);

        return new SalesDocumentFileDto(
            FileName: $"{dto.DocumentNumber}.pdf",
            ContentType: "application/pdf",
            Content: pdf);
    }

    public async Task<SalesDocumentSendResultDto> SendAsync(
        SalesDocumentType type,
        Guid id,
        SendSalesDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.CrmSalesDocuments
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id && x.DocumentType == type, cancellationToken)
            ?? throw new NotFoundException(nameof(CrmSalesDocuments), id);

        if (!Enum.TryParse<SalesDocumentChannel>(request.Channel?.Trim(), ignoreCase: true, out var channel)
            || !Enum.IsDefined(channel))
        {
            throw new ValidationAppException("Choose Email or WhatsApp as the delivery channel.");
        }

        var fallbackRecipient = channel == SalesDocumentChannel.Email
            ? entity.CustomerEmail
            : entity.CustomerPhone;
        var recipient = (string.IsNullOrWhiteSpace(request.Recipient) ? fallbackRecipient : request.Recipient)?.Trim();

        if (string.IsNullOrWhiteSpace(recipient))
        {
            throw new ValidationAppException(channel == SalesDocumentChannel.Email
                ? "Add a customer email address or enter a recipient email."
                : "Add a customer phone number or enter a WhatsApp number.");
        }

        if (channel == SalesDocumentChannel.Email && !EmailPattern.IsMatch(recipient))
        {
            throw new ValidationAppException("Enter a valid recipient email address.");
        }

        if (channel == SalesDocumentChannel.WhatsApp && DigitsOnly(recipient).Length < 6)
        {
            throw new ValidationAppException("Enter a valid WhatsApp number including the country code.");
        }

        var preparedBy = await LoadPreparedByAsync(entity.CreatorId, cancellationToken);
        var dto = Map(entity, preparedBy);
        var pdf = _renderer.Render(dto);
        var result = await _delivery.SendAsync(
            dto,
            channel,
            recipient,
            string.IsNullOrWhiteSpace(request.Message) ? null : request.Message.Trim(),
            pdf,
            cancellationToken);

        if (result.Delivered)
        {
            var now = _clock.UtcNow;
            if (entity.Status is SalesDocumentStatus.Draft or SalesDocumentStatus.Rejected)
            {
                entity.Status = SalesDocumentStatus.Sent;
            }

            entity.SentAt = now;
            entity.SentChannel = channel;
            entity.SentTo = recipient;
            entity.LastModificationTime = now;
            entity.LastModifierId = _currentUser.UserId;
            entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

            await _db.SaveChangesAsync(cancellationToken);
        }

        return result;
    }

    private async Task<string> NextDocumentNumberAsync(
        SalesDocumentType type,
        int year,
        CancellationToken cancellationToken)
    {
        var prefix = $"{type.ToPrefix()}-{year}-";

        var numbers = await _db.CrmSalesDocuments
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == _currentUser.TenantId &&
                        x.DocumentType == type &&
                        x.DocumentNumber.StartsWith(prefix))
            .Select(x => x.DocumentNumber)
            .ToListAsync(cancellationToken);

        var next = 1;
        foreach (var number in numbers)
        {
            if (number.Length > prefix.Length &&
                int.TryParse(number[prefix.Length..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) &&
                parsed >= next)
            {
                next = parsed + 1;
            }
        }

        return $"{prefix}{next:0000}";
    }

    private async Task EnsureLeadExistsAsync(Guid? leadId, CancellationToken cancellationToken)
    {
        if (leadId is null)
        {
            return;
        }

        var exists = await _db.CrmLeads
            .AsNoTracking()
            .AnyAsync(x => x.Id == leadId.Value, cancellationToken);

        if (!exists)
        {
            throw new ValidationAppException("Choose a lead from your workspace.");
        }
    }

    private async Task<string> LoadPreparedByAsync(Guid? userId, CancellationToken cancellationToken)
    {
        if (userId is null)
        {
            return "Sales team";
        }

        var user = await _db.Users
            .AsNoTracking()
            .Where(x => x.Id == userId.Value)
            .Select(x => new { x.DisplayName, x.Email })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return "Sales team";
        }

        return string.IsNullOrWhiteSpace(user.DisplayName) ? user.Email : user.DisplayName;
    }

    private static SalesDocumentSummaryDto BuildSummary(
        SalesDocumentType type,
        IReadOnlyList<CrmSalesDocuments> documents,
        DateTime today)
    {
        var label = type.ToLabel().ToLowerInvariant();
        var count = documents.Count;
        var draft = documents.Count(x => x.Status == SalesDocumentStatus.Draft);
        var sent = documents.Count(x => x.Status == SalesDocumentStatus.Sent);
        var accepted = documents.Count(x => x.Status == SalesDocumentStatus.Accepted);
        var rejected = documents.Count(x => x.Status == SalesDocumentStatus.Rejected);
        var totalValue = documents.Where(x => x.Status != SalesDocumentStatus.Rejected).Sum(x => x.Total);
        var sentValue = documents.Where(x => x.Status == SalesDocumentStatus.Sent).Sum(x => x.Total);
        var acceptedValue = documents.Where(x => x.Status == SalesDocumentStatus.Accepted).Sum(x => x.Total);
        var expiring = documents.Count(x =>
            x.Status is SalesDocumentStatus.Draft or SalesDocumentStatus.Sent &&
            x.ValidUntil.HasValue &&
            x.ValidUntil.Value.Date >= today &&
            x.ValidUntil.Value.Date <= today.AddDays(7));

        string insight;
        if (count == 0)
        {
            insight = $"Create the first {label} to start tracking value, validity and customer follow-ups.";
        }
        else if (accepted > 0)
        {
            insight = $"{count} {(count == 1 ? label : label + "s")} worth {Money(totalValue)} are on record. " +
                      $"{accepted} accepted for {Money(acceptedValue)} and {sent} awaiting a customer decision.";
        }
        else
        {
            insight = $"{count} {(count == 1 ? label : label + "s")} worth {Money(totalValue)} are on record. " +
                      $"{draft} in draft and {sent} sent awaiting a decision.";
        }

        if (expiring > 0)
        {
            insight += $" {expiring} {(expiring == 1 ? "document expires" : "documents expire")} within 7 days.";
        }

        return new SalesDocumentSummaryDto(
            DocumentCount: count,
            DraftCount: draft,
            SentCount: sent,
            AcceptedCount: accepted,
            RejectedCount: rejected,
            ExpiringSoonCount: expiring,
            TotalValue: totalValue,
            SentValue: sentValue,
            AcceptedValue: acceptedValue,
            Insight: insight);
    }

    private static void ApplyFields(CrmSalesDocuments entity, SalesDocumentRequest request, DateTime issueDate)
    {
        entity.Title = request.Title.Trim();
        entity.LeadId = request.LeadId;
        entity.CustomerName = request.CustomerName.Trim();
        entity.CompanyName = Clean(request.CompanyName);
        entity.CustomerEmail = Clean(request.CustomerEmail);
        entity.CustomerPhone = Clean(request.CustomerPhone);
        entity.CustomerAddress = Clean(request.CustomerAddress);
        entity.IssueDate = issueDate;
        entity.ValidUntil = request.ValidUntil?.Date;
        entity.Currency = request.Currency.Trim().ToUpperInvariant();
        entity.Notes = Clean(request.Notes);
        entity.Terms = Clean(request.Terms);
    }

    private static void ApplyItemsAndTotals(
        CrmSalesDocuments entity,
        SalesDocumentRequest request,
        DateTime now)
    {
        var items = BuildItems(entity, request, now);
        entity.Items = items;
        ApplyTotals(entity, items, request);
    }

    private static List<CrmSalesDocumentItems> BuildItems(
        CrmSalesDocuments entity,
        SalesDocumentRequest request,
        DateTime now)
    {
        var items = new List<CrmSalesDocumentItems>();
        var position = 1;

        foreach (var requestItem in request.Items)
        {
            var quantity = decimal.Round(requestItem.Quantity, 2, MidpointRounding.AwayFromZero);
            var unitPrice = decimal.Round(requestItem.UnitPrice, 2, MidpointRounding.AwayFromZero);
            items.Add(new CrmSalesDocumentItems
            {
                TenantId = entity.TenantId,
                SalesDocumentId = entity.Id,
                Position = position++,
                Description = requestItem.Description.Trim(),
                Quantity = quantity,
                UnitPrice = unitPrice,
                LineTotal = decimal.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero),
                CreationTime = now,
                CreatorId = entity.CreatorId ?? entity.LastModifierId
            });
        }

        return items;
    }

    private static void ApplyTotals(
        CrmSalesDocuments entity,
        IReadOnlyList<CrmSalesDocumentItems> items,
        SalesDocumentRequest request)
    {
        var subtotal = decimal.Round(items.Sum(x => x.LineTotal), 2, MidpointRounding.AwayFromZero);
        var requestedDiscount = decimal.Round(Math.Max(0m, request.DiscountAmount), 2, MidpointRounding.AwayFromZero);
        var discount = Math.Min(requestedDiscount, subtotal);
        var taxPercent = decimal.Round(Math.Clamp(request.TaxPercent, 0m, 100m), 2, MidpointRounding.AwayFromZero);
        var taxable = subtotal - discount;
        var tax = decimal.Round(taxable * taxPercent / 100m, 2, MidpointRounding.AwayFromZero);

        entity.Subtotal = subtotal;
        entity.DiscountAmount = discount;
        entity.TaxPercent = taxPercent;
        entity.TaxAmount = tax;
        entity.Total = decimal.Round(taxable + tax, 2, MidpointRounding.AwayFromZero);
    }

    private static SalesDocumentListDto MapList(CrmSalesDocuments entity) => new(
        Id: entity.Id,
        DocumentType: entity.DocumentType,
        DocumentNumber: entity.DocumentNumber,
        Title: entity.Title,
        CustomerName: entity.CustomerName,
        CompanyName: entity.CompanyName,
        CustomerEmail: entity.CustomerEmail,
        CustomerPhone: entity.CustomerPhone,
        Status: entity.Status,
        StatusLabel: entity.Status.ToLabel(),
        StatusTone: entity.Status.ToTone(),
        IssueDate: entity.IssueDate,
        ValidUntil: entity.ValidUntil,
        Currency: entity.Currency,
        Subtotal: entity.Subtotal,
        DiscountAmount: entity.DiscountAmount,
        TaxPercent: entity.TaxPercent,
        TaxAmount: entity.TaxAmount,
        Total: entity.Total,
        ItemCount: entity.Items.Count,
        SentAt: entity.SentAt,
        ChannelLabel: entity.SentChannel?.ToLabel(),
        SentTo: entity.SentTo,
        LeadId: entity.LeadId,
        CreationTime: entity.CreationTime);

    private static SalesDocumentDto Map(CrmSalesDocuments entity, string preparedBy) => new(
        Id: entity.Id,
        DocumentType: entity.DocumentType,
        TypeLabel: entity.DocumentType.ToLabel(),
        DocumentNumber: entity.DocumentNumber,
        Title: entity.Title,
        Status: entity.Status,
        StatusLabel: entity.Status.ToLabel(),
        StatusTone: entity.Status.ToTone(),
        CustomerName: entity.CustomerName,
        CompanyName: entity.CompanyName,
        CustomerEmail: entity.CustomerEmail,
        CustomerPhone: entity.CustomerPhone,
        CustomerAddress: entity.CustomerAddress,
        LeadId: entity.LeadId,
        IssueDate: entity.IssueDate,
        ValidUntil: entity.ValidUntil,
        Currency: entity.Currency,
        Notes: entity.Notes,
        Terms: entity.Terms,
        DiscountAmount: entity.DiscountAmount,
        TaxPercent: entity.TaxPercent,
        Subtotal: entity.Subtotal,
        TaxAmount: entity.TaxAmount,
        Total: entity.Total,
        SentAt: entity.SentAt,
        SentChannel: entity.SentChannel,
        ChannelLabel: entity.SentChannel?.ToLabel(),
        SentTo: entity.SentTo,
        PreparedBy: preparedBy,
        CreationTime: entity.CreationTime,
        Items: entity.Items
            .OrderBy(x => x.Position)
            .Select(x => new SalesDocumentItemDto(
                x.Id,
                x.Position,
                x.Description,
                x.Quantity,
                x.UnitPrice,
                x.LineTotal))
            .ToList());

    private static DateTime NormalizeDate(DateTime value, DateTime fallback) =>
        value == default ? fallback : value.Date;

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string DigitsOnly(string value) =>
        new(value.Where(char.IsDigit).ToArray());

    private static string Money(decimal value) =>
        "$" + value.ToString("N0", CultureInfo.InvariantCulture);
}
