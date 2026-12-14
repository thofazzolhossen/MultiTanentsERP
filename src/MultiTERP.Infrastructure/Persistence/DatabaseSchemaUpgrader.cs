using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Domain.Common;

namespace MultiTERP.Infrastructure.Persistence;

/// <summary>
/// Brings databases created by an older model up to the current one.
/// <c>EnsureCreated</c> only builds the schema when the database is empty, so
/// databases that predate a new table or the shared <see cref="AuditableEntity"/>
/// columns need these steps. Every step is a no-op on a fresh database.
/// </summary>
internal static class DatabaseSchemaUpgrader
{
    private static readonly (string Legacy, string Current)[] LegacyAuditColumns =
    [
        ("CreatedAtUtc", nameof(AuditableEntity.CreationTime)),
        ("LastModifiedAtUtc", nameof(AuditableEntity.LastModificationTime)),
        ("DeletedAtUtc", nameof(AuditableEntity.DeletionTime))
    ];

    private static readonly (string Name, string Definition)[] AuditColumns =
    [
        (nameof(AuditableEntity.ConcurrencyStamp), "nvarchar(40) NOT NULL DEFAULT ''"),
        (nameof(AuditableEntity.CreationTime), "datetime2 NOT NULL DEFAULT SYSUTCDATETIME()"),
        (nameof(AuditableEntity.CreatorId), "uniqueidentifier NULL"),
        (nameof(AuditableEntity.LastModificationTime), "datetime2 NULL"),
        (nameof(AuditableEntity.LastModifierId), "uniqueidentifier NULL"),
        (nameof(AuditableEntity.IsDeleted), "bit NOT NULL DEFAULT 0"),
        (nameof(AuditableEntity.DeleterId), "uniqueidentifier NULL"),
        (nameof(AuditableEntity.DeletionTime), "datetime2 NULL")
    ];

    public static async Task UpgradeAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken = default)
    {
        if (!db.Database.IsSqlServer())
        {
            return;
        }

        var allTables = db.Model.GetEntityTypes()
            .Select(t => t.GetTableName())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Modules added after the database was first created are missing their
        // tables entirely (EnsureCreated does not add new tables to an existing
        // database), so create them before patching the audit columns.
        await CreateMissingTablesAsync(db, allTables, cancellationToken);

        var auditableTables = db.Model.GetEntityTypes()
            .Where(t => typeof(AuditableEntity).IsAssignableFrom(t.ClrType))
            .Select(t => t.GetTableName())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var table in auditableTables)
        {
            await RenameLegacyColumnsAsync(db, table, cancellationToken);
            await AddMissingAuditColumnsAsync(db, table, cancellationToken);
        }
    }

    /// <summary>
    /// Creates the tables that exist in the current model but not in the
    /// database yet. The model's create script is replayed batch by batch and
    /// statements for objects that already exist are ignored, so only the
    /// missing tables (and their indexes) are added.
    /// </summary>
    private static async Task CreateMissingTablesAsync(
        ApplicationDbContext db,
        IReadOnlyCollection<string> tableNames,
        CancellationToken cancellationToken)
    {
        var existingTables = await db.Database
            .SqlQueryRaw<string>("SELECT [t].[name] AS [Value] FROM sys.tables AS [t]")
            .ToListAsync(cancellationToken);

        var existing = existingTables.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (tableNames.All(existing.Contains))
        {
            return;
        }

        foreach (var batch in SplitCreateScript(db.Database.GenerateCreateScript()))
        {
            var sql = $"""
                BEGIN TRY
                    {batch}
                END TRY
                BEGIN CATCH
                    -- 2714 = object already exists, 1913 = index already exists,
                    -- 1779 = constraint already exists.
                    IF ERROR_NUMBER() NOT IN (2714, 1913, 1779)
                    BEGIN
                        THROW;
                    END
                END CATCH
                """;

            await db.Database.ExecuteSqlRawAsync(sql, cancellationToken);
        }
    }

    private static IEnumerable<string> SplitCreateScript(string script)
    {
        return Regex
            .Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
            .Select(batch => batch.Trim())
            .Where(batch => batch.Length > 0);
    }

    private static async Task RenameLegacyColumnsAsync(
        ApplicationDbContext db,
        string table,
        CancellationToken cancellationToken)
    {
        foreach (var (legacy, current) in LegacyAuditColumns)
        {
            var sql = $"""
                IF OBJECT_ID(N'[dbo].[{table}]', N'U') IS NOT NULL
                   AND COL_LENGTH(N'dbo.{table}', N'{legacy}') IS NOT NULL
                   AND COL_LENGTH(N'dbo.{table}', N'{current}') IS NULL
                BEGIN
                    EXEC sp_rename N'dbo.{table}.{legacy}', N'{current}', N'COLUMN';
                END
                """;

            await db.Database.ExecuteSqlRawAsync(sql, cancellationToken);
        }
    }

    private static async Task AddMissingAuditColumnsAsync(
        ApplicationDbContext db,
        string table,
        CancellationToken cancellationToken)
    {
        foreach (var (column, definition) in AuditColumns)
        {
            var sql = $"""
                IF OBJECT_ID(N'[dbo].[{table}]', N'U') IS NOT NULL
                   AND COL_LENGTH(N'dbo.{table}', N'{column}') IS NULL
                BEGIN
                    ALTER TABLE [dbo].[{table}] ADD [{column}] {definition};
                END
                """;

            await db.Database.ExecuteSqlRawAsync(sql, cancellationToken);
        }
    }
}
