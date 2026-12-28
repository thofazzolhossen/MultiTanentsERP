using System.Globalization;
using System.Text;
using ExcelDataReader;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

/// <summary>
/// Imports daily attendance rows from an Excel (.xls / .xlsx) workbook.
/// The first sheet must contain a header row; the remaining rows are validated
/// and inserted or updated per employee and attendance date.
/// </summary>
public sealed class AttendanceImportService : IAttendanceImportService
{
    private const int MaxDataRows = 5000;

    private const string EmployeeNoColumn = "employeeno";
    private const string AttendanceDateColumn = "attendancedate";
    private const string CheckInColumn = "checkin";
    private const string CheckOutColumn = "checkout";
    private const string StatusColumn = "status";
    private const string RemarksColumn = "remarks";

    private static readonly string[] RequiredColumns = { EmployeeNoColumn, AttendanceDateColumn };

    private static readonly Dictionary<string, string> HeaderAliases = new(StringComparer.Ordinal)
    {
        ["employeeno"] = EmployeeNoColumn,
        ["employeenumber"] = EmployeeNoColumn,
        ["employeeid"] = EmployeeNoColumn,
        ["employee"] = EmployeeNoColumn,
        ["employeecode"] = EmployeeNoColumn,
        ["empno"] = EmployeeNoColumn,
        ["empcode"] = EmployeeNoColumn,
        ["code"] = EmployeeNoColumn,
        ["attendancedate"] = AttendanceDateColumn,
        ["date"] = AttendanceDateColumn,
        ["day"] = AttendanceDateColumn,
        ["attendanceday"] = AttendanceDateColumn,
        ["checkin"] = CheckInColumn,
        ["checkintime"] = CheckInColumn,
        ["intime"] = CheckInColumn,
        ["timein"] = CheckInColumn,
        ["punchin"] = CheckInColumn,
        ["checkout"] = CheckOutColumn,
        ["checkouttime"] = CheckOutColumn,
        ["outtime"] = CheckOutColumn,
        ["timeout"] = CheckOutColumn,
        ["punchout"] = CheckOutColumn,
        ["status"] = StatusColumn,
        ["attendancestatus"] = StatusColumn,
        ["remarks"] = RemarksColumn,
        ["remark"] = RemarksColumn,
        ["notes"] = RemarksColumn,
        ["note"] = RemarksColumn
    };

    private static readonly Dictionary<string, string> ColumnDisplayNames = new(StringComparer.Ordinal)
    {
        [EmployeeNoColumn] = "Employee No",
        [AttendanceDateColumn] = "Attendance Date",
        [CheckInColumn] = "Check In",
        [CheckOutColumn] = "Check Out",
        [StatusColumn] = "Status",
        [RemarksColumn] = "Remarks"
    };

    private static readonly string[] DateFormats =
    {
        "yyyy-MM-dd", "yyyy/MM/dd", "dd/MM/yyyy", "dd-MM-yyyy",
        "MM/dd/yyyy", "d MMM yyyy", "dd MMM yyyy", "d-MMM-yyyy", "dd-MMM-yyyy"
    };

    private static readonly string[] TimeFormats =
    {
        @"hh\:mm", @"h\:mm", @"hh\:mm\:ss", @"h\:mm\:ss",
        "h:mm tt", "hh:mm tt", "H:mm", "HH:mm"
    };

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    static AttendanceImportService()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public AttendanceImportService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<AttendanceImportResultDto> ImportAsync(
        Stream stream,
        string fileName,
        AttendanceImportRequest? organizationScope = null,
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

                Dictionary<string, int> headers;
                try
                {
                    headers = ReadHeaders(reader);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    throw Unreadable(ex);
                }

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
                    return Fatal($"The file contains too many rows. Upload at most {MaxDataRows} rows at a time.");
                }

                if (rows.Count == 0)
                {
                    return Fatal("No data rows were found in the file.");
                }

                var employees = await _db.Employees
                    .AsNoTracking()
                    .Where(e => e.IsActive)
                    .ToListAsync(cancellationToken);
                var employeesByNo = employees
                    .Where(e => !string.IsNullOrWhiteSpace(e.EmployeeNo))
                    .GroupBy(e => e.EmployeeNo.Trim(), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

                var catalog = await AttendanceTimingCatalog.LoadAsync(_db, cancellationToken);
                var now = _clock.UtcNow;
                var tenantId = _currentUser.TenantId ?? Guid.Empty;
                var actorId = _currentUser.UserId;

                var imported = 0;
                var updated = 0;
                var skipped = 0;
                var failed = 0;
                var errors = new List<AttendanceImportErrorDto>();
                var seenKeys = new HashSet<(Guid EmployeeId, DateTime Date)>();

                foreach (var row in rows)
                {
                    var employeeNo = GetText(row.Values, headers, EmployeeNoColumn) ?? string.Empty;
                    var rowErrors = new List<string>();

                    if (string.IsNullOrWhiteSpace(employeeNo))
                    {
                        rowErrors.Add("Employee number is required.");
                    }

                    DateTime attendanceDate = default;
                    var dateValue = GetValue(row.Values, headers, AttendanceDateColumn);
                    if (dateValue is null || !TryParseDate(dateValue, out attendanceDate))
                    {
                        rowErrors.Add("Attendance date is invalid.");
                    }

                    DateTime? checkIn = null;
                    DateTime? checkOut = null;

                    if (rowErrors.Count == 0)
                    {
                        var checkInValue = GetValue(row.Values, headers, CheckInColumn);
                        if (checkInValue is not null && !IsBlank(checkInValue))
                        {
                            if (TryParseTime(checkInValue, out var checkInTime))
                            {
                                checkIn = attendanceDate.Date + checkInTime;
                            }
                            else
                            {
                                rowErrors.Add("Check in time is invalid.");
                            }
                        }

                        var checkOutValue = GetValue(row.Values, headers, CheckOutColumn);
                        if (checkOutValue is not null && !IsBlank(checkOutValue))
                        {
                            if (TryParseTime(checkOutValue, out var checkOutTime))
                            {
                                checkOut = attendanceDate.Date + checkOutTime;
                            }
                            else
                            {
                                rowErrors.Add("Check out time is invalid.");
                            }
                        }
                    }

                    if (checkIn.HasValue && checkOut.HasValue && checkOut.Value <= checkIn.Value)
                    {
                        checkOut = checkOut.Value.AddDays(1);
                    }

                    var statusText = GetText(row.Values, headers, StatusColumn);
                    string? status = null;
                    if (!string.IsNullOrWhiteSpace(statusText))
                    {
                        if (AttendanceStatusValues.TryCanonicalize(statusText, out var canonical))
                        {
                            status = canonical;
                        }
                        else
                        {
                            rowErrors.Add($"Attendance status '{statusText}' is not recognised.");
                        }
                    }
                    else if (rowErrors.Count == 0)
                    {
                        status = checkIn.HasValue && checkOut.HasValue
                            ? AttendanceStatusValues.Present
                            : checkIn.HasValue
                                ? AttendanceStatusValues.MissingCheckOut
                                : checkOut.HasValue
                                    ? AttendanceStatusValues.MissingCheckIn
                                    : AttendanceStatusValues.Absent;
                    }

                    if (!employeesByNo.TryGetValue(employeeNo.Trim(), out var employee))
                    {
                        if (!string.IsNullOrWhiteSpace(employeeNo))
                        {
                            rowErrors.Add($"Employee '{employeeNo.Trim()}' was not found or is inactive.");
                        }
                    }

                    if (rowErrors.Count > 0 || employee is null || status is null)
                    {
                        failed++;
                        errors.Add(new AttendanceImportErrorDto(
                            row.Number, employeeNo, string.Join(" ", rowErrors)));
                        continue;
                    }

                    if (!seenKeys.Add((employee.Id, attendanceDate.Date)))
                    {
                        skipped++;
                        errors.Add(new AttendanceImportErrorDto(
                            row.Number, employeeNo,
                            $"Duplicate attendance row for {attendanceDate:yyyy-MM-dd} in the file."));
                        continue;
                    }

                    var remarks = GetText(row.Values, headers, RemarksColumn);
                    if (remarks is { Length: > 1000 })
                    {
                        remarks = remarks[..1000];
                    }

                    var outcome = await AttendanceRecordSync.SyncManualAsync(
                        _db,
                        tenantId,
                        actorId,
                        now,
                        employee,
                        attendanceDate.Date,
                        checkIn,
                        checkOut,
                        status,
                        remarks,
                        catalog,
                        AttendanceSourceValues.Import,
                        cancellationToken);

                    if (outcome == AttendanceSyncOutcome.Created)
                    {
                        imported++;
                    }
                    else
                    {
                        updated++;
                    }
                }

                var safeFileName = string.IsNullOrWhiteSpace(fileName)
                    ? "attendance.xlsx"
                    : Path.GetFileName(fileName);
                if (safeFileName.Length > 260)
                {
                    safeFileName = safeFileName[..260];
                }

                var fileType = Path.GetExtension(fileName ?? string.Empty).TrimStart('.').ToLowerInvariant();
                if (fileType.Length > 10)
                {
                    fileType = fileType[..10];
                }

                var errorSummary = errors.Count == 0
                    ? null
                    : string.Join(" | ", errors.Take(10).Select(e => $"Row {e.RowNumber}: {e.Message}"));
                if (errorSummary is { Length: > 4000 })
                {
                    errorSummary = errorSummary[..4000];
                }

                var batch = new AttendanceImportBatch
                {
                    TenantId = tenantId,
                    FileName = safeFileName,
                    FileType = fileType,
                    TotalRows = rows.Count,
                    ImportedRows = imported,
                    UpdatedRows = updated,
                    SkippedRows = skipped,
                    FailedRows = failed,
                    Status = failed == 0 && skipped == 0
                        ? "Completed"
                        : (imported + updated > 0 ? "PartiallyCompleted" : "Failed"),
                    ErrorSummary = errorSummary,
                    ImportedBy = actorId,
                    ImportedAt = now,
                    CreationTime = now,
                    CreatorId = actorId,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                };
                batch.ApplyOrganizationScope(organizationScope);

                _db.AttendanceImportBatches.Add(batch);
                await _db.SaveChangesAsync(cancellationToken);

                var succeeded = imported + updated;
                var message = succeeded == 0
                    ? "No attendance rows were imported. Fix the listed rows and try again."
                    : $"Imported {imported} and updated {updated} attendance row{(succeeded == 1 ? string.Empty : "s")}" +
                      (skipped > 0 ? $"; skipped {skipped}" : string.Empty) +
                      (failed > 0 ? $"; failed {failed}" : string.Empty) + ".";

                return new AttendanceImportResultDto(
                    succeeded > 0,
                    message,
                    rows.Count,
                    imported,
                    updated,
                    skipped,
                    failed,
                    batch.Id,
                    errors);
            }
        }
        finally
        {
            buffered?.Dispose();
        }
    }

    public async Task<IReadOnlyList<AttendanceImportBatchDto>> GetHistoryAsync(
        CancellationToken cancellationToken = default)
    {
        var batches = await _db.AttendanceImportBatches
            .AsNoTracking()
            .OrderByDescending(x => x.ImportedAt)
            .ToListAsync(cancellationToken);

        return batches.Select(x => x.ToDto()).ToList();
    }

    private static InvalidDataException Unreadable(Exception inner) =>
        new("The file could not be read as an Excel workbook. Save it as .xls or .xlsx and try again.", inner);

    private static AttendanceImportResultDto Fatal(string message) =>
        new(false, message, 0, 0, 0, 0, 0, null, Array.Empty<AttendanceImportErrorDto>());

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

    private static List<ImportRow> ReadDataRows(
        IExcelDataReader reader,
        CancellationToken cancellationToken,
        out bool tooMany)
    {
        var rows = new List<ImportRow>();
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
            var blank = true;

            for (var index = 0; index < reader.FieldCount; index++)
            {
                var value = reader.GetValue(index);
                values[index] = value;
                if (!IsBlank(value))
                {
                    blank = false;
                }
            }

            if (blank)
            {
                continue;
            }

            if (rows.Count >= MaxDataRows)
            {
                tooMany = true;
                break;
            }

            rows.Add(new ImportRow(rowNumber, values));
        }

        return rows;
    }

    private static object? GetValue(object?[] values, Dictionary<string, int> headers, string column)
    {
        if (!headers.TryGetValue(column, out var index) || index < 0 || index >= values.Length)
        {
            return null;
        }

        return values[index];
    }

    private static string? GetText(object?[] values, Dictionary<string, int> headers, string column)
    {
        var value = GetValue(values, headers, column);
        var text = ToText(value);
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static string? ToText(object? value) => value switch
    {
        null => null,
        string text => text,
        DateTime date => date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        double number => number.ToString(CultureInfo.InvariantCulture),
        _ => value.ToString()
    };

    private static bool IsBlank(object? value) =>
        value is null ||
        (value is string text && string.IsNullOrWhiteSpace(text));

    private static string Normalize(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }

    private static bool TryParseDate(object? value, out DateTime date)
    {
        date = default;

        if (value is DateTime dateTime)
        {
            if (dateTime == DateTime.MinValue)
            {
                return false;
            }

            date = dateTime.Date;
            return true;
        }

        if (value is double number)
        {
            if (number <= 0 || number > 2958465)
            {
                return false;
            }

            date = DateTime.FromOADate(number).Date;
            return true;
        }

        if (value is string text && !string.IsNullOrWhiteSpace(text))
        {
            var trimmed = text.Trim();
            if (DateTime.TryParseExact(
                    trimmed,
                    DateFormats,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var exact))
            {
                date = exact.Date;
                return true;
            }

            if (DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ||
                DateTime.TryParse(trimmed, CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed))
            {
                date = parsed.Date;
                return true;
            }
        }

        return false;
    }

    private static bool TryParseTime(object? value, out TimeSpan time)
    {
        time = default;

        if (value is DateTime dateTime)
        {
            time = dateTime.TimeOfDay;
            return true;
        }

        if (value is TimeSpan span)
        {
            if (span < TimeSpan.Zero || span >= TimeSpan.FromDays(1))
            {
                return false;
            }

            time = span;
            return true;
        }

        if (value is double number)
        {
            var fraction = number - Math.Floor(number);
            if (fraction < 0 || fraction >= 1)
            {
                return false;
            }

            time = TimeSpan.FromDays(fraction);
            return true;
        }

        if (value is string text && !string.IsNullOrWhiteSpace(text))
        {
            var trimmed = text.Trim();

            if (TimeSpan.TryParseExact(
                    trimmed,
                    TimeFormats,
                    CultureInfo.InvariantCulture,
                    out var exactSpan) ||
                TimeSpan.TryParse(trimmed, CultureInfo.InvariantCulture, out exactSpan))
            {
                if (exactSpan >= TimeSpan.Zero && exactSpan < TimeSpan.FromDays(1))
                {
                    time = exactSpan;
                    return true;
                }
            }

            if (DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate) ||
                DateTime.TryParse(trimmed, CultureInfo.CurrentCulture, DateTimeStyles.None, out parsedDate))
            {
                time = parsedDate.TimeOfDay;
                return true;
            }
        }

        return false;
    }

    private sealed record ImportRow(int Number, object?[] Values);
}
