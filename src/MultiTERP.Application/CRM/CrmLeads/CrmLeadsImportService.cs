using System.Globalization;
using System.Text;
using ExcelDataReader;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

/// <summary>
/// Imports leads from an Excel (.xls / .xlsx) workbook. The first sheet must
/// contain a header row; the remaining rows are validated and inserted.
/// </summary>
public sealed class CrmLeadsImportService : ICrmLeadsImportService
{
    private const int MaxDataRows = 5000;

    private const string NameColumn = "name";
    private const string CompanyColumn = "companyname";
    private const string EmailColumn = "email";
    private const string PhoneColumn = "phone";
    private const string BudgetColumn = "estimatedbudget";
    private const string CustomerTypeColumn = "customertypename";
    private const string LeadSourceColumn = "leadsourcename";
    private const string LeadStageColumn = "leadstagename";
    private const string ServiceColumn = "servicename";
    private const string AssignedToColumn = "assignedto";
    private const string ExpectedCloseColumn = "expectedclosedate";
    private const string NextFollowUpColumn = "nextfollowupdate";
    private const string ExternalIdColumn = "externalid";
    private const string RemarksColumn = "remarks";
    private const string IsConvertedColumn = "isconvertedtodeal";
    private const string ConvertedTimeColumn = "convertedtodealtime";

    private static readonly string[] RequiredColumns =
    {
        NameColumn, CompanyColumn, EmailColumn, PhoneColumn,
        CustomerTypeColumn, LeadSourceColumn, LeadStageColumn, ServiceColumn
    };

    private static readonly Dictionary<string, string> HeaderAliases = new(StringComparer.Ordinal)
    {
        ["name"] = NameColumn,
        ["lead"] = NameColumn,
        ["leadname"] = NameColumn,
        ["company"] = CompanyColumn,
        ["companyname"] = CompanyColumn,
        ["email"] = EmailColumn,
        ["emailaddress"] = EmailColumn,
        ["phone"] = PhoneColumn,
        ["phonenumber"] = PhoneColumn,
        ["budget"] = BudgetColumn,
        ["estimatedbudget"] = BudgetColumn,
        ["customertype"] = CustomerTypeColumn,
        ["customertypename"] = CustomerTypeColumn,
        ["leadsource"] = LeadSourceColumn,
        ["leadsourcename"] = LeadSourceColumn,
        ["leadstage"] = LeadStageColumn,
        ["leadstagename"] = LeadStageColumn,
        ["stage"] = LeadStageColumn,
        ["service"] = ServiceColumn,
        ["servicename"] = ServiceColumn,
        ["assigned"] = AssignedToColumn,
        ["assignedto"] = AssignedToColumn,
        ["assigneduser"] = AssignedToColumn,
        ["assignedusername"] = AssignedToColumn,
        ["expectedclose"] = ExpectedCloseColumn,
        ["expectedclosedate"] = ExpectedCloseColumn,
        ["nextfollowup"] = NextFollowUpColumn,
        ["nextfollowupdate"] = NextFollowUpColumn,
        ["followup"] = NextFollowUpColumn,
        ["externalid"] = ExternalIdColumn,
        ["external"] = ExternalIdColumn,
        ["remarks"] = RemarksColumn,
        ["remark"] = RemarksColumn,
        ["notes"] = RemarksColumn,
        ["isconvertedtodeal"] = IsConvertedColumn,
        ["converted"] = IsConvertedColumn,
        ["convertedtodeal"] = IsConvertedColumn,
        ["convertedtodealtime"] = ConvertedTimeColumn,
        ["converteddate"] = ConvertedTimeColumn,
        ["convertedon"] = ConvertedTimeColumn
    };

    private static readonly Dictionary<string, string> ColumnDisplayNames = new(StringComparer.Ordinal)
    {
        [NameColumn] = "Name",
        [CompanyColumn] = "Company Name",
        [EmailColumn] = "Email",
        [PhoneColumn] = "Phone",
        [BudgetColumn] = "Estimated Budget",
        [CustomerTypeColumn] = "Customer Type",
        [LeadSourceColumn] = "Lead Source",
        [LeadStageColumn] = "Lead Stage",
        [ServiceColumn] = "Service",
        [AssignedToColumn] = "Assigned To",
        [ExpectedCloseColumn] = "Expected Close Date",
        [NextFollowUpColumn] = "Next Follow Up",
        [ExternalIdColumn] = "External ID",
        [RemarksColumn] = "Remarks",
        [IsConvertedColumn] = "Is Converted To Deal",
        [ConvertedTimeColumn] = "Converted To Deal Time"
    };

    private static readonly string[] DateFormats =
    {
        "yyyy-MM-dd", "yyyy/MM/dd", "dd/MM/yyyy", "dd-MM-yyyy",
        "MM/dd/yyyy", "d MMM yyyy", "dd MMM yyyy", "d-MMM-yyyy", "dd-MMM-yyyy"
    };

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IValidator<CrmLeadsRequest> _validator;

    static CrmLeadsImportService()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public CrmLeadsImportService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        IValidator<CrmLeadsRequest> validator)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _validator = validator;
    }

    public async Task<CrmLeadsImportResultDto> ImportAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        Stream source = stream;
        MemoryStream? buffered = null;

        if (!stream.CanSeek)
        {
            buffered = new MemoryStream();
            await stream.CopyToAsync(buffered, cancellationToken);
            buffered.Position = 0;
            source = buffered;
        }

        try
        {
            IExcelDataReader reader;

            try
            {
                reader = ExcelReaderFactory.CreateReader(source);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw Unreadable(ex);
            }

            using (reader)
            {
                bool hasHeader;
                try
                {
                    hasHeader = reader.Read();
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    throw Unreadable(ex);
                }

                if (!hasHeader)
                {
                    return Fatal("The Excel file does not contain any data.");
                }

                var headers = ReadHeaders(reader);
                var missing = RequiredColumns
                    .Where(column => !headers.ContainsKey(column))
                    .Select(column => ColumnDisplayNames[column])
                    .ToList();

                if (missing.Count > 0)
                {
                    return Fatal("Missing required columns: " + string.Join(", ", missing) + ".");
                }

                var rows = ReadDataRows(reader, cancellationToken, out var tooMany);
                if (tooMany)
                {
                    return Fatal($"The file contains too many rows. Upload at most {MaxDataRows} leads at a time.");
                }

                var lookups = await LoadLookupsAsync(cancellationToken);
                var existingEmails = new HashSet<string>(
                    await _db.CrmLeads
                        .AsNoTracking()
                        .Select(x => x.Email)
                        .ToListAsync(cancellationToken),
                    StringComparer.OrdinalIgnoreCase);

                var seenEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var entities = new List<CrmLeads>();
                var histories = new List<LeadStageHistories>();
                var errors = new List<CrmLeadsImportRowError>();

                var now = _clock.UtcNow;
                var actorId = _currentUser.UserId;

                foreach (var row in rows)
                {
                    var rowErrors = new List<string>();
                    var suppressedLookupErrors = new HashSet<string>(StringComparer.Ordinal);

                    var request = new CrmLeadsRequest
                    {
                        Name = GetText(row.Values, headers, NameColumn) ?? string.Empty,
                        CompanyName = GetText(row.Values, headers, CompanyColumn) ?? string.Empty,
                        Email = GetText(row.Values, headers, EmailColumn) ?? string.Empty,
                        Phone = GetText(row.Values, headers, PhoneColumn) ?? string.Empty,
                        EstimatedBudget = GetDecimal(row.Values, headers, BudgetColumn, rowErrors),
                        ExpectedCloseDate = GetDate(row.Values, headers, ExpectedCloseColumn, "Expected close date", rowErrors),
                        NextFollowUpDate = GetDate(row.Values, headers, NextFollowUpColumn, "Next follow up date", rowErrors),
                        Remarks = GetText(row.Values, headers, RemarksColumn),
                        ExternalId = GetText(row.Values, headers, ExternalIdColumn),
                        ConvertedToDealTime = GetDate(row.Values, headers, ConvertedTimeColumn, "Converted to deal date", rowErrors),
                        IsConvertedToDeal = GetBool(row.Values, headers, IsConvertedColumn, rowErrors)
                    };

                    request.CustomerTypeId = ResolveLookup(
                        lookups.CustomerTypes, GetText(row.Values, headers, CustomerTypeColumn),
                        "Customer type", nameof(CrmLeadsRequest.CustomerTypeId), rowErrors, suppressedLookupErrors);

                    request.LeadSourceId = ResolveLookup(
                        lookups.LeadSources, GetText(row.Values, headers, LeadSourceColumn),
                        "Lead source", nameof(CrmLeadsRequest.LeadSourceId), rowErrors, suppressedLookupErrors);

                    request.LeadStageId = ResolveLookup(
                        lookups.LeadStages, GetText(row.Values, headers, LeadStageColumn),
                        "Lead stage", nameof(CrmLeadsRequest.LeadStageId), rowErrors, suppressedLookupErrors);

                    request.ServiceId = ResolveLookup(
                        lookups.Services, GetText(row.Values, headers, ServiceColumn),
                        "Service", nameof(CrmLeadsRequest.ServiceId), rowErrors, suppressedLookupErrors);

                    var assignedTo = GetText(row.Values, headers, AssignedToColumn);
                    if (!string.IsNullOrWhiteSpace(assignedTo))
                    {
                        if (lookups.Users.TryGetValue(assignedTo.Trim(), out var userId))
                        {
                            request.AssignedUserId = userId;
                        }
                        else
                        {
                            rowErrors.Add($"Assigned user '{assignedTo.Trim()}' was not found for this tenant.");
                        }
                    }

                    var validation = await _validator.ValidateAsync(request, cancellationToken);
                    foreach (var failure in validation.Errors)
                    {
                        if (suppressedLookupErrors.Contains(failure.PropertyName))
                        {
                            continue;
                        }

                        if (!rowErrors.Contains(failure.ErrorMessage))
                        {
                            rowErrors.Add(failure.ErrorMessage);
                        }
                    }

                    if (rowErrors.Count > 0)
                    {
                        errors.Add(new CrmLeadsImportRowError(row.Number, string.Join(" ", rowErrors)));
                        continue;
                    }

                    var email = (request.Email ?? string.Empty).Trim();
                    if (existingEmails.Contains(email))
                    {
                        errors.Add(new CrmLeadsImportRowError(
                            row.Number, $"A lead with email '{email}' already exists."));
                        continue;
                    }

                    if (!seenEmails.Add(email))
                    {
                        errors.Add(new CrmLeadsImportRowError(
                            row.Number, $"Email '{email}' is duplicated in the file."));
                        continue;
                    }

                    var entity = new CrmLeads
                    {
                        TenantId = _currentUser.TenantId,
                        CreationTime = now,
                        CreatorId = actorId,
                        ConcurrencyStamp = Guid.NewGuid().ToString("N")
                    };

                    entity.Apply(request);

                    entities.Add(entity);
                    histories.Add(new LeadStageHistories
                    {
                        TenantId = _currentUser.TenantId,
                        LeadId = entity.Id,
                        NewStageId = entity.LeadStageId,
                        Remarks = "Lead imported from Excel.",
                        CreationTime = now,
                        CreatorId = actorId
                    });
                }

                if (entities.Count > 0)
                {
                    _db.CrmLeads.AddRange(entities);
                    _db.LeadStageHistories.AddRange(histories);
                    await _db.SaveChangesAsync(cancellationToken);
                }

                var imported = entities.Count;
                var skipped = errors.Count;

                var message = imported == 0
                    ? skipped == 0
                        ? "No data rows were found in the file."
                        : "No leads were imported. Fix the listed rows and try again."
                    : skipped == 0
                        ? $"Imported {imported} lead{(imported == 1 ? string.Empty : "s")}."
                        : $"Imported {imported} lead{(imported == 1 ? string.Empty : "s")}; skipped {skipped} row{(skipped == 1 ? string.Empty : "s")}.";

                return new CrmLeadsImportResultDto(imported > 0, message, rows.Count, imported, skipped, errors);
            }
        }
        finally
        {
            buffered?.Dispose();
        }
    }

    private static InvalidDataException Unreadable(Exception inner) =>
        new("The file could not be read as an Excel workbook. Save it as .xls or .xlsx and try again.", inner);

    private static CrmLeadsImportResultDto Fatal(string message) =>
        new(false, message, 0, 0, 0, Array.Empty<CrmLeadsImportRowError>());

    private static Dictionary<string, int> ReadHeaders(IExcelDataReader reader)
    {
        var headers = new Dictionary<string, int>(StringComparer.Ordinal);

        for (var index = 0; index < reader.FieldCount; index++)
        {
            var text = ToText(reader.GetValue(index));
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            var normalized = Normalize(text);
            if (HeaderAliases.TryGetValue(normalized, out var column) && !headers.ContainsKey(column))
            {
                headers[column] = index;
            }
        }

        return headers;
    }

    private static string Normalize(string text)
    {
        var characters = text
            .Where(char.IsLetterOrDigit)
            .Select(char.ToLowerInvariant)
            .ToArray();

        return new string(characters);
    }

    private static List<SheetRow> ReadDataRows(
        IExcelDataReader reader,
        CancellationToken cancellationToken,
        out bool tooMany)
    {
        var rows = new List<SheetRow>();
        var rowNumber = 1;
        tooMany = false;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            bool hasRow;
            try
            {
                hasRow = reader.Read();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw Unreadable(ex);
            }

            if (!hasRow)
            {
                break;
            }

            rowNumber++;
            var values = new object?[reader.FieldCount];
            for (var index = 0; index < values.Length; index++)
            {
                values[index] = reader.GetValue(index);
            }

            if (IsEmptyRow(values))
            {
                continue;
            }

            rows.Add(new SheetRow(rowNumber, values));

            if (rows.Count > MaxDataRows)
            {
                tooMany = true;
                break;
            }
        }

        return rows;
    }

    private static bool IsEmptyRow(object?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(ToText(value)))
            {
                return false;
            }
        }

        return true;
    }

    private static object? GetValue(
        object?[] values,
        IReadOnlyDictionary<string, int> headers,
        string column)
    {
        if (!headers.TryGetValue(column, out var index) || index < 0 || index >= values.Length)
        {
            return null;
        }

        return values[index];
    }

    private static string? GetText(
        object?[] values,
        IReadOnlyDictionary<string, int> headers,
        string column)
    {
        var text = ToText(GetValue(values, headers, column));

        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static string ToText(object? value)
    {
        if (value is null || value is DBNull)
        {
            return string.Empty;
        }

        if (value is DateTime date)
        {
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static decimal GetDecimal(
        object?[] values,
        IReadOnlyDictionary<string, int> headers,
        string column,
        List<string> errors)
    {
        var value = GetValue(values, headers, column);
        if (value is null || value is DBNull)
        {
            return 0m;
        }

        if (value is double or float or decimal or int or long or short)
        {
            return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }

        var text = ToText(value).Trim();
        if (text.Length == 0)
        {
            return 0m;
        }

        if (decimal.TryParse(
                text,
                NumberStyles.Number | NumberStyles.AllowCurrencySymbol,
                CultureInfo.InvariantCulture,
                out var parsed))
        {
            return parsed;
        }

        errors.Add($"Estimated budget '{text}' is not a valid number.");
        return 0m;
    }

    private static bool GetBool(
        object?[] values,
        IReadOnlyDictionary<string, int> headers,
        string column,
        List<string> errors)
    {
        var value = GetValue(values, headers, column);
        if (value is null || value is DBNull)
        {
            return false;
        }

        if (value is bool boolean)
        {
            return boolean;
        }

        if (value is double number)
        {
            return Math.Abs(number - 1d) < 0.000001d;
        }

        var text = ToText(value).Trim();
        if (text.Length == 0)
        {
            return false;
        }

        switch (text.ToLowerInvariant())
        {
            case "1":
            case "true":
            case "yes":
            case "y":
                return true;
            case "0":
            case "false":
            case "no":
            case "n":
                return false;
            default:
                errors.Add($"Is converted to deal '{text}' must be Yes or No.");
                return false;
        }
    }

    private static DateTime? GetDate(
        object?[] values,
        IReadOnlyDictionary<string, int> headers,
        string column,
        string label,
        List<string> errors)
    {
        var value = GetValue(values, headers, column);
        if (value is null || value is DBNull)
        {
            return null;
        }

        if (value is DateTime date)
        {
            return date.Date;
        }

        if (value is double oaDate)
        {
            try
            {
                return DateTime.FromOADate(oaDate).Date;
            }
            catch (ArgumentException)
            {
                errors.Add($"{label} '{oaDate}' is not a valid date.");
                return null;
            }
        }

        var text = ToText(value).Trim();
        if (text.Length == 0)
        {
            return null;
        }

        if (DateTime.TryParseExact(
                text,
                DateFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed) ||
            DateTime.TryParse(
                text,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out parsed))
        {
            return parsed.Date;
        }

        errors.Add($"{label} '{text}' is not a valid date. Use yyyy-MM-dd.");
        return null;
    }

    private static Guid ResolveLookup(
        IReadOnlyDictionary<string, Guid> lookup,
        string? value,
        string label,
        string propertyName,
        List<string> errors,
        HashSet<string> suppressedValidatorErrors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Guid.Empty;
        }

        var key = value.Trim();
        if (lookup.TryGetValue(key, out var id))
        {
            return id;
        }

        errors.Add($"{label} '{key}' was not found for this tenant.");
        suppressedValidatorErrors.Add(propertyName);
        return Guid.Empty;
    }

    private async Task<ImportLookups> LoadLookupsAsync(CancellationToken cancellationToken)
    {
        var customerTypes = await _db.CustomerTypes
            .AsNoTracking()
            .Select(x => new LookupItem(x.Id, x.Name))
            .ToListAsync(cancellationToken);

        var leadSources = await _db.LeadSources
            .AsNoTracking()
            .Select(x => new LookupItem(x.Id, x.Name))
            .ToListAsync(cancellationToken);

        var leadStages = await _db.LeadStages
            .AsNoTracking()
            .Select(x => new LookupItem(x.Id, x.Name))
            .ToListAsync(cancellationToken);

        var services = await _db.Services
            .AsNoTracking()
            .Select(x => new LookupItem(x.Id, x.Name))
            .ToListAsync(cancellationToken);

        var users = await _db.Users
            .AsNoTracking()
            .Where(x => !x.IsHost && x.IsActive)
            .Select(x => new UserLookupItem(x.Id, x.DisplayName, x.Email))
            .ToListAsync(cancellationToken);

        var userLookup = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var user in users)
        {
            if (!string.IsNullOrWhiteSpace(user.DisplayName))
            {
                userLookup.TryAdd(user.DisplayName.Trim(), user.Id);
            }

            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                userLookup.TryAdd(user.Email.Trim(), user.Id);
            }
        }

        return new ImportLookups(
            ToLookup(customerTypes),
            ToLookup(leadSources),
            ToLookup(leadStages),
            ToLookup(services),
            userLookup);
    }

    private static Dictionary<string, Guid> ToLookup(IEnumerable<LookupItem> items)
    {
        var lookup = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            if (!string.IsNullOrWhiteSpace(item.Name))
            {
                lookup.TryAdd(item.Name.Trim(), item.Id);
            }
        }

        return lookup;
    }

    private sealed record SheetRow(int Number, object?[] Values);

    private sealed record LookupItem(Guid Id, string Name);

    private sealed record UserLookupItem(Guid Id, string DisplayName, string Email);

    private sealed record ImportLookups(
        IReadOnlyDictionary<string, Guid> CustomerTypes,
        IReadOnlyDictionary<string, Guid> LeadSources,
        IReadOnlyDictionary<string, Guid> LeadStages,
        IReadOnlyDictionary<string, Guid> Services,
        IReadOnlyDictionary<string, Guid> Users);
}
