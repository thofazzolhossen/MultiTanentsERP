using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Application.Sales;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Infrastructure.Documents;

/// <summary>
/// Sends generated sales documents and invoices by email or WhatsApp. Tenant-configured
/// credentials from Delivery Settings are preferred and fall back to
/// <c>DocumentDelivery</c> configuration. When outbound providers are not
/// configured the service degrades gracefully: email is written to a local
/// outbox (.eml + PDF) and WhatsApp returns a wa.me share link so the user can
/// attach the downloaded PDF manually.
/// </summary>
public sealed class SalesDocumentDeliveryService : ISalesDocumentDeliveryService, ISalesInvoiceDeliveryService
{
    private readonly SalesDocumentDeliveryOptions _options;
    private readonly IApplicationDbContext? _db;
    private readonly ICurrentUserService? _currentUser;

    public SalesDocumentDeliveryService(IConfiguration configuration)
        : this(configuration, null, null)
    {
    }

    public SalesDocumentDeliveryService(
        IConfiguration configuration,
        IApplicationDbContext? db,
        ICurrentUserService? currentUser)
    {
        _options = SalesDocumentDeliveryOptions.FromConfiguration(configuration);
        _db = db;
        _currentUser = currentUser;
    }

    public Task<SalesDocumentSendResultDto> SendAsync(
        SalesDocumentDto document,
        SalesDocumentChannel channel,
        string recipient,
        string? message,
        byte[] pdf,
        CancellationToken cancellationToken = default) =>
        SendCoreAsync(
            DeliveryDocument.From(document),
            channel,
            recipient,
            message,
            pdf,
            cancellationToken);

    public Task<SalesDocumentSendResultDto> SendAsync(
        SalesInvoiceDto invoice,
        SalesDocumentChannel channel,
        string recipient,
        string? message,
        byte[] pdf,
        CancellationToken cancellationToken = default) =>
        SendCoreAsync(
            DeliveryDocument.From(invoice),
            channel,
            recipient,
            message,
            pdf,
            cancellationToken);

    private async Task<SalesDocumentSendResultDto> SendCoreAsync(
        DeliveryDocument document,
        SalesDocumentChannel channel,
        string recipient,
        string? message,
        byte[] pdf,
        CancellationToken cancellationToken)
    {
        var options = await ResolveOptionsAsync(cancellationToken);

        return channel == SalesDocumentChannel.WhatsApp
            ? await SendWhatsAppAsync(document, recipient, message, pdf, options, cancellationToken)
            : await SendEmailAsync(document, recipient, message, pdf, options, cancellationToken);
    }

    /// <summary>
    /// Loads the current tenant's saved delivery settings and overlays them on
    /// the app configuration. Secrets stay server-side and are never logged.
    /// </summary>
    private async Task<SalesDocumentDeliveryOptions> ResolveOptionsAsync(CancellationToken cancellationToken)
    {
        if (_db is null || _currentUser?.TenantId is not Guid tenantId)
        {
            return _options;
        }

        var saved = await _db.DocumentDeliverySettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);

        if (saved is null)
        {
            return _options;
        }

        return new SalesDocumentDeliveryOptions
        {
            OutboxPath = _options.OutboxPath,
            EmailHost = saved.EmailEnabled
                ? FirstNonEmpty(saved.EmailHost, _options.EmailHost)
                : string.Empty,
            EmailPort = saved.EmailEnabled ? saved.EmailPort : _options.EmailPort,
            EmailUseSsl = saved.EmailEnabled ? saved.EmailUseSsl : _options.EmailUseSsl,
            EmailUserName = saved.EmailEnabled
                ? FirstNonEmpty(saved.EmailUserName, _options.EmailUserName)
                : string.Empty,
            EmailPassword = saved.EmailEnabled
                ? FirstNonEmpty(saved.EmailPassword, _options.EmailPassword)
                : string.Empty,
            EmailFromAddress = FirstNonEmpty(saved.EmailFromAddress, _options.EmailFromAddress),
            EmailFromName = FirstNonEmpty(saved.EmailFromName, _options.EmailFromName),
            WhatsAppPhoneNumberId = saved.WhatsAppEnabled
                ? FirstNonEmpty(saved.WhatsAppPhoneNumberId, _options.WhatsAppPhoneNumberId)
                : string.Empty,
            WhatsAppAccessToken = saved.WhatsAppEnabled
                ? FirstNonEmpty(saved.WhatsAppAccessToken, _options.WhatsAppAccessToken)
                : string.Empty,
            WhatsAppApiVersion = FirstNonEmpty(saved.WhatsAppApiVersion, _options.WhatsAppApiVersion)
        };
    }

    private static string FirstNonEmpty(string? preferred, string? fallback) =>
        !string.IsNullOrWhiteSpace(preferred)
            ? preferred
            : fallback ?? string.Empty;

    private async Task<SalesDocumentSendResultDto> SendEmailAsync(
        DeliveryDocument document,
        string recipient,
        string? message,
        byte[] pdf,
        SalesDocumentDeliveryOptions options,
        CancellationToken cancellationToken)
    {
        var fileName = $"{SafeFileStem(document.DocumentNumber)}.pdf";
        var subject = $"{document.TypeLabel} {document.DocumentNumber} - {document.Title}";
        var body = BuildBody(document, message);

        if (!string.IsNullOrWhiteSpace(options.EmailHost))
        {
            using var mail = new MailMessage
            {
                From = new MailAddress(options.EmailFromAddress, options.EmailFromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };
            mail.To.Add(new MailAddress(recipient));
            mail.Attachments.Add(new Attachment(new MemoryStream(pdf), fileName, "application/pdf"));

            using var client = new SmtpClient(options.EmailHost, options.EmailPort)
            {
                EnableSsl = options.EmailUseSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };

            if (!string.IsNullOrWhiteSpace(options.EmailUserName))
            {
                client.Credentials = new NetworkCredential(options.EmailUserName, options.EmailPassword);
            }

            await client.SendMailAsync(mail, cancellationToken);

            return new SalesDocumentSendResultDto(
                Delivered: true,
                ManualAction: false,
                Channel: nameof(SalesDocumentChannel.Email),
                ChannelLabel: "Email",
                Recipient: recipient,
                Message: $"{document.TypeLabel} {document.DocumentNumber} emailed to {recipient}.",
                ShareUrl: null,
                OutboxFile: null);
        }

        // Fallback: write the message and PDF into the local outbox folder so the
        // workflow still completes without SMTP credentials.
        var outbox = ResolveOutboxDirectory(options);
        Directory.CreateDirectory(outbox);

        var emlName = $"{SafeFileStem(document.DocumentNumber)}-{SafeFileStem(recipient)}.eml";
        var emlPath = Path.Combine(outbox, emlName);
        var pdfPath = Path.Combine(outbox, fileName);

        await File.WriteAllBytesAsync(pdfPath, pdf, cancellationToken);
        var eml = BuildEml(options, subject, body, recipient, fileName, pdf);
        await File.WriteAllTextAsync(emlPath, eml, Encoding.UTF8, cancellationToken);

        return new SalesDocumentSendResultDto(
            Delivered: true,
            ManualAction: false,
            Channel: nameof(SalesDocumentChannel.Email),
            ChannelLabel: "Email",
            Recipient: recipient,
            Message: $"Email delivery is disabled or SMTP is not configured, so the email was queued in the local outbox ({emlName}).",
            ShareUrl: null,
            OutboxFile: emlName);
    }

    private async Task<SalesDocumentSendResultDto> SendWhatsAppAsync(
        DeliveryDocument document,
        string recipient,
        string? message,
        byte[] pdf,
        SalesDocumentDeliveryOptions options,
        CancellationToken cancellationToken)
    {
        var digits = NormalizePhone(recipient);
        var caption = BuildWhatsAppCaption(document, message);

        if (!string.IsNullOrWhiteSpace(options.WhatsAppPhoneNumberId) &&
            !string.IsNullOrWhiteSpace(options.WhatsAppAccessToken))
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
                var mediaId = await UploadWhatsAppMediaAsync(
                    http, document, pdf, options, cancellationToken);

                var payload = new
                {
                    messaging_product = "whatsapp",
                    recipient_type = "individual",
                    to = digits,
                    type = "document",
                    document = new
                    {
                        id = mediaId,
                        filename = $"{SafeFileStem(document.DocumentNumber)}.pdf",
                        caption
                    }
                };

                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    $"https://graph.facebook.com/{options.WhatsAppApiVersion}/{options.WhatsAppPhoneNumberId}/messages");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.WhatsAppAccessToken);
                request.Content = new StringContent(
                    JsonSerializer.Serialize(payload),
                    Encoding.UTF8,
                    "application/json");

                using var response = await http.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    throw new HttpRequestException(
                        $"WhatsApp message failed with status {(int)response.StatusCode}.");
                }

                return new SalesDocumentSendResultDto(
                    Delivered: true,
                    ManualAction: false,
                    Channel: nameof(SalesDocumentChannel.WhatsApp),
                    ChannelLabel: "WhatsApp",
                    Recipient: recipient,
                    Message: $"{document.TypeLabel} {document.DocumentNumber} sent on WhatsApp to {recipient}.",
                    ShareUrl: null,
                    OutboxFile: null);
            }
            catch (Exception exception) when (
                exception is HttpRequestException or TaskCanceledException or JsonException)
            {
                var shareUrl = BuildWhatsAppShareUrl(digits, caption);
                return new SalesDocumentSendResultDto(
                    Delivered: false,
                    ManualAction: true,
                    Channel: nameof(SalesDocumentChannel.WhatsApp),
                    ChannelLabel: "WhatsApp",
                    Recipient: recipient,
                    Message: "WhatsApp Business could not be reached. Download the PDF and send it using the share link.",
                    ShareUrl: shareUrl,
                    OutboxFile: null);
            }
        }

        return new SalesDocumentSendResultDto(
            Delivered: false,
            ManualAction: true,
            Channel: nameof(SalesDocumentChannel.WhatsApp),
            ChannelLabel: "WhatsApp",
            Recipient: recipient,
            Message: "WhatsApp Business is not connected. The PDF is ready to download; use the share link to attach it in WhatsApp.",
            ShareUrl: BuildWhatsAppShareUrl(digits, caption),
            OutboxFile: null);
    }

    private async Task<string> UploadWhatsAppMediaAsync(
        HttpClient http,
        DeliveryDocument document,
        byte[] pdf,
        SalesDocumentDeliveryOptions options,
        CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("whatsapp"), "messaging_product");

        var file = new ByteArrayContent(pdf);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "file", $"{SafeFileStem(document.DocumentNumber)}.pdf");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://graph.facebook.com/{options.WhatsAppApiVersion}/{options.WhatsAppPhoneNumberId}/media");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.WhatsAppAccessToken);
        request.Content = form;

        using var response = await http.SendAsync(request, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"WhatsApp media upload failed with status {(int)response.StatusCode}.");
        }

        using var parsed = JsonDocument.Parse(json);
        if (!parsed.RootElement.TryGetProperty("id", out var idElement))
        {
            throw new JsonException("WhatsApp media upload did not return an id.");
        }

        return idElement.GetString() ?? throw new JsonException("WhatsApp media id was empty.");
    }

    private static string ResolveOutboxDirectory(SalesDocumentDeliveryOptions options)
    {
        var configured = options.OutboxPath;
        if (string.IsNullOrWhiteSpace(configured))
        {
            configured = "outbox";
        }

        return Path.IsPathRooted(configured)
            ? configured
            : Path.Combine(AppContext.BaseDirectory, configured);
    }

    private string BuildBody(DeliveryDocument document, string? message)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Hello {document.CustomerName},");
        builder.AppendLine();
        builder.AppendLine($"Please find attached {document.TypeLabel.ToLowerInvariant()} {document.DocumentNumber} - {document.Title}.");
        builder.AppendLine($"Total: {document.Currency} {document.Total.ToString("N2", CultureInfo.InvariantCulture)}");
        if (document.DueDate.HasValue && !string.IsNullOrWhiteSpace(document.DueLabel))
        {
            builder.AppendLine($"{document.DueLabel}: {document.DueDate.Value:dd MMM yyyy}");
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            builder.AppendLine();
            builder.AppendLine(message);
        }

        if (!string.IsNullOrWhiteSpace(document.Notes))
        {
            builder.AppendLine();
            builder.AppendLine(document.Notes);
        }

        builder.AppendLine();
        builder.AppendLine($"Regards,");
        builder.AppendLine(document.PreparedBy);
        builder.AppendLine("MultiTERP Sales");
        return builder.ToString();
    }

    private static string BuildEml(
        SalesDocumentDeliveryOptions options,
        string subject,
        string body,
        string recipient,
        string pdfFileName,
        byte[] pdf)
    {
        var boundary = "----MultiTERP_" + Guid.NewGuid().ToString("N");
        var builder = new StringBuilder();
        builder.AppendLine($"From: {FormatAddress(options.EmailFromName, options.EmailFromAddress)}");
        builder.AppendLine($"To: {recipient}");
        builder.AppendLine($"Subject: =?UTF-8?B?{Convert.ToBase64String(Encoding.UTF8.GetBytes(subject))}?=");
        builder.AppendLine($"Date: {DateTime.UtcNow.ToString("R", CultureInfo.InvariantCulture)}");
        builder.AppendLine("MIME-Version: 1.0");
        builder.AppendLine($"Content-Type: multipart/mixed; boundary=\"{boundary}\"");
        builder.AppendLine();
        builder.AppendLine($"--{boundary}");
        builder.AppendLine("Content-Type: text/plain; charset=utf-8");
        builder.AppendLine("Content-Transfer-Encoding: base64");
        builder.AppendLine();
        builder.AppendLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(body), Base64FormattingOptions.InsertLineBreaks));
        builder.AppendLine($"--{boundary}");
        builder.AppendLine($"Content-Type: application/pdf; name=\"{pdfFileName}\"");
        builder.AppendLine("Content-Transfer-Encoding: base64");
        builder.AppendLine($"Content-Disposition: attachment; filename=\"{pdfFileName}\"");
        builder.AppendLine();
        builder.AppendLine(Convert.ToBase64String(pdf, Base64FormattingOptions.InsertLineBreaks));
        builder.AppendLine($"--{boundary}--");
        return builder.ToString();
    }

    private static string BuildWhatsAppCaption(DeliveryDocument document, string? message)
    {
        var due = document.DueDate.HasValue && !string.IsNullOrWhiteSpace(document.DueLabel)
            ? $" {document.DueLabel} {document.DueDate.Value:dd MMM yyyy}."
            : string.Empty;
        var summary = $"{document.TypeLabel} {document.DocumentNumber} - {document.Title}. " +
                      $"Total: {document.Currency} {document.Total.ToString("N2", CultureInfo.InvariantCulture)}." +
                      due;

        return string.IsNullOrWhiteSpace(message) ? summary : $"{message}\n\n{summary}";
    }

    private static string BuildWhatsAppShareUrl(string digits, string caption) =>
        $"https://wa.me/{digits}?text={Uri.EscapeDataString(caption)}";

    private static string NormalizePhone(string value)
    {
        var digits = new string(value.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("00", StringComparison.Ordinal))
        {
            digits = digits[2..];
        }

        return digits;
    }

    private static string SafeFileStem(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(value
            .Select(character => invalid.Contains(character) || character == '@' || character == '+'
                ? '-'
                : character)
            .ToArray());
        return cleaned.Trim('-', '.', ' ');
    }

    private static string FormatAddress(string name, string address) =>
        string.IsNullOrWhiteSpace(name) ? address : $"\"{name.Replace("\"", string.Empty)}\" <{address}>";
}

public sealed class SalesDocumentDeliveryOptions
{
    public string OutboxPath { get; init; } = "outbox";

    public string EmailHost { get; init; } = string.Empty;
    public int EmailPort { get; init; } = 587;
    public bool EmailUseSsl { get; init; } = true;
    public string EmailUserName { get; init; } = string.Empty;
    public string EmailPassword { get; init; } = string.Empty;
    public string EmailFromAddress { get; init; } = "no-reply@multiterp.local";
    public string EmailFromName { get; init; } = "MultiTERP Sales";

    public string WhatsAppPhoneNumberId { get; init; } = string.Empty;
    public string WhatsAppAccessToken { get; init; } = string.Empty;
    public string WhatsAppApiVersion { get; init; } = "v20.0";

    public static SalesDocumentDeliveryOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection("DocumentDelivery");
        var email = section.GetSection("Email");
        var whatsApp = section.GetSection("WhatsApp");

        var port = 587;
        if (int.TryParse(email["Port"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedPort) &&
            parsedPort > 0)
        {
            port = parsedPort;
        }

        var useSsl = true;
        if (bool.TryParse(email["UseSsl"], out var parsedSsl))
        {
            useSsl = parsedSsl;
        }

        return new SalesDocumentDeliveryOptions
        {
            OutboxPath = section["OutboxPath"] ?? "outbox",
            EmailHost = email["Host"] ?? string.Empty,
            EmailPort = port,
            EmailUseSsl = useSsl,
            EmailUserName = email["UserName"] ?? string.Empty,
            EmailPassword = email["Password"] ?? string.Empty,
            EmailFromAddress = string.IsNullOrWhiteSpace(email["FromAddress"])
                ? "no-reply@multiterp.local"
                : email["FromAddress"]!,
            EmailFromName = string.IsNullOrWhiteSpace(email["FromName"])
                ? "MultiTERP Sales"
                : email["FromName"]!,
            WhatsAppPhoneNumberId = whatsApp["PhoneNumberId"] ?? string.Empty,
            WhatsAppAccessToken = whatsApp["AccessToken"] ?? string.Empty,
            WhatsAppApiVersion = string.IsNullOrWhiteSpace(whatsApp["ApiVersion"])
                ? "v20.0"
                : whatsApp["ApiVersion"]!
        };
    }
}

/// <summary>
/// Channel-neutral view of a payable document shared by quotations, proposals
/// and invoices so email and WhatsApp delivery only have one code path.
/// </summary>
internal sealed record DeliveryDocument(
    string TypeLabel,
    string DocumentNumber,
    string Title,
    string CustomerName,
    string Currency,
    decimal Total,
    string? DueLabel,
    DateTime? DueDate,
    string? Notes,
    string PreparedBy)
{
    public static DeliveryDocument From(SalesDocumentDto document) => new(
        TypeLabel: document.TypeLabel,
        DocumentNumber: document.DocumentNumber,
        Title: document.Title,
        CustomerName: document.CustomerName,
        Currency: document.Currency,
        Total: document.Total,
        DueLabel: document.ValidUntil.HasValue ? "Valid until" : null,
        DueDate: document.ValidUntil,
        Notes: document.Notes,
        PreparedBy: document.PreparedBy);

    public static DeliveryDocument From(SalesInvoiceDto invoice) => new(
        TypeLabel: invoice.TypeLabel,
        DocumentNumber: invoice.InvoiceNumber,
        Title: string.IsNullOrWhiteSpace(invoice.SalesOrderTitle)
            ? $"Sales order {invoice.SalesOrderNumber}"
            : invoice.SalesOrderTitle,
        CustomerName: invoice.CustomerName,
        Currency: invoice.Currency,
        Total: invoice.Total,
        DueLabel: invoice.DueDate.HasValue ? "Due date" : null,
        DueDate: invoice.DueDate,
        Notes: invoice.Notes,
        PreparedBy: invoice.PreparedBy);
}
