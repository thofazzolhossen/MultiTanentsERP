using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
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

        // LocalDB creates databases with AUTO_CLOSE enabled. After an idle
        // gap the database shuts down and the next pooled connection can stall
        // until the 30s SQL command timeout. Keep it open for the app lifetime.
        await db.Database.ExecuteSqlRawAsync(
            """
            IF (SELECT is_auto_close_on FROM sys.databases WHERE name = DB_NAME()) = 1
                ALTER DATABASE CURRENT SET AUTO_CLOSE OFF;
            """,
            cancellationToken);

        var allTables = db.Model.GetEntityTypes()
            .Select(t => t.GetTableName())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Older branches shipped a differently named sales-document schema.
        // Move it aside so the current model can create the expected tables.
        await PrepareLegacySalesDocumentsAsync(db, cancellationToken);

        // Modules added after the database was first created are missing their
        // tables entirely (EnsureCreated does not add new tables to an existing
        // database), so create them before patching the audit columns.
        await CreateMissingTablesAsync(db, allTables, cancellationToken);

        // The monthly target owner column/index was added after the table first
        // shipped, so patch databases that already have the older shape.
        await UpgradeMonthlyTargetsAsync(db, cancellationToken);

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

        // Any other column added to the model after a table was first created is
        // patched in so existing databases match the current EF model.
        await AddMissingColumnsAsync(db, cancellationToken);

        // Copy any preserved legacy sales-document rows into the new tables.
        await MigrateLegacySalesDocumentsAsync(db, cancellationToken);
    }

    /// <summary>
    /// Detects the earlier sales-document table shape (string-backed type/status
    /// and columns such as <c>CurrencyCode</c> / <c>LastSentTime</c>). Rows are
    /// copied to temporary tables, the old tables are dropped and the current
    /// model recreates them; migration restores the rows afterwards.
    /// </summary>
    private static async Task PrepareLegacySalesDocumentsAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var isLegacy = await db.Database
            .SqlQueryRaw<int>(
                """
                SELECT CASE
                    WHEN OBJECT_ID(N'[dbo].[CrmSalesDocuments]', N'U') IS NOT NULL
                     AND COL_LENGTH(N'dbo.CrmSalesDocuments', N'Currency') IS NULL
                     AND COL_LENGTH(N'dbo.CrmSalesDocuments', N'CurrencyCode') IS NOT NULL
                    THEN 1 ELSE 0
                END AS [Value]
                """)
            .SingleAsync(cancellationToken);

        if (isLegacy != 1)
        {
            return;
        }

        await db.Database.ExecuteSqlRawAsync(
            """
            DROP TABLE IF EXISTS [dbo].[CrmSalesDocumentItems_Legacy];
            DROP TABLE IF EXISTS [dbo].[CrmSalesDocuments_Legacy];

            IF OBJECT_ID(N'[dbo].[CrmSalesDocumentItems]', N'U') IS NOT NULL
            BEGIN
                SELECT * INTO [dbo].[CrmSalesDocumentItems_Legacy]
                FROM [dbo].[CrmSalesDocumentItems];
            END

            IF OBJECT_ID(N'[dbo].[CrmSalesDocuments]', N'U') IS NOT NULL
            BEGIN
                SELECT * INTO [dbo].[CrmSalesDocuments_Legacy]
                FROM [dbo].[CrmSalesDocuments];
            END

            IF OBJECT_ID(N'[dbo].[CrmSalesDocumentItems]', N'U') IS NOT NULL
            BEGIN
                DROP TABLE [dbo].[CrmSalesDocumentItems];
            END

            IF OBJECT_ID(N'[dbo].[CrmSalesDocuments]', N'U') IS NOT NULL
            BEGIN
                DROP TABLE [dbo].[CrmSalesDocuments];
            END
            """,
            cancellationToken);
    }

    private static async Task MigrateLegacySalesDocumentsAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlRawAsync(
            """
            IF OBJECT_ID(N'[dbo].[CrmSalesDocuments_Legacy]', N'U') IS NOT NULL
            BEGIN
                INSERT INTO [dbo].[CrmSalesDocuments]
                    ([Id], [TenantId], [DocumentType], [DocumentNumber], [Title], [Status],
                     [CustomerName], [CompanyName], [CustomerEmail], [CustomerPhone], [CustomerAddress],
                     [LeadId], [IssueDate], [ValidUntil], [Currency], [Notes], [Terms],
                     [Subtotal], [DiscountAmount], [TaxPercent], [TaxAmount], [Total],
                     [SentAt], [SentChannel], [SentTo],
                     [ConcurrencyStamp], [CreationTime], [CreatorId], [LastModificationTime],
                     [LastModifierId], [IsDeleted], [DeleterId], [DeletionTime])
                SELECT
                    [legacy].[Id],
                    [legacy].[TenantId],
                    CASE
                        WHEN LOWER(LTRIM(RTRIM(CAST([legacy].[DocumentType] AS nvarchar(100))))) IN (N'1', N'proposal') THEN 1
                        ELSE 2
                    END,
                    [legacy].[DocumentNumber],
                    [legacy].[Title],
                    CASE LOWER(LTRIM(RTRIM(CAST([legacy].[Status] AS nvarchar(100)))))
                        WHEN N'1' THEN 1
                        WHEN N'sent' THEN 1
                        WHEN N'2' THEN 2
                        WHEN N'accepted' THEN 2
                        WHEN N'3' THEN 3
                        WHEN N'rejected' THEN 3
                        ELSE 0
                    END,
                    [legacy].[CustomerName],
                    [legacy].[CompanyName],
                    [legacy].[Email],
                    [legacy].[Phone],
                    [legacy].[BillingAddress],
                    [legacy].[LeadId],
                    [legacy].[IssueDate],
                    [legacy].[ValidUntil],
                    ISNULL(NULLIF([legacy].[CurrencyCode], N''), N'USD'),
                    [legacy].[Notes],
                    [legacy].[Terms],
                    [legacy].[Subtotal],
                    [legacy].[DiscountAmount],
                    [legacy].[TaxRatePercent],
                    [legacy].[TaxAmount],
                    [legacy].[TotalAmount],
                    [legacy].[LastSentTime],
                    CASE LOWER(LTRIM(RTRIM(CAST([legacy].[LastSentChannel] AS nvarchar(100)))))
                        WHEN N'1' THEN 1
                        WHEN N'email' THEN 1
                        WHEN N'2' THEN 2
                        WHEN N'whatsapp' THEN 2
                        ELSE NULL
                    END,
                    [legacy].[LastSentTo],
                    ISNULL(NULLIF([legacy].[ConcurrencyStamp], N''), REPLACE(CONVERT(nvarchar(36), NEWID()), N'-', N'')),
                    ISNULL([legacy].[CreationTime], SYSUTCDATETIME()),
                    [legacy].[CreatorId],
                    [legacy].[LastModificationTime],
                    [legacy].[LastModifierId],
                    ISNULL([legacy].[IsDeleted], 0),
                    [legacy].[DeleterId],
                    [legacy].[DeletionTime]
                FROM [dbo].[CrmSalesDocuments_Legacy] AS [legacy]
                WHERE NOT EXISTS (
                    SELECT 1 FROM [dbo].[CrmSalesDocuments] AS [current]
                    WHERE [current].[Id] = [legacy].[Id]);
            END

            IF OBJECT_ID(N'[dbo].[CrmSalesDocumentItems_Legacy]', N'U') IS NOT NULL
            BEGIN
                INSERT INTO [dbo].[CrmSalesDocumentItems]
                    ([Id], [TenantId], [SalesDocumentId], [Position], [Description],
                     [Quantity], [UnitPrice], [LineTotal],
                     [ConcurrencyStamp], [CreationTime], [CreatorId], [LastModificationTime],
                     [LastModifierId], [IsDeleted], [DeleterId], [DeletionTime])
                SELECT
                    [legacy].[Id],
                    [legacy].[TenantId],
                    [legacy].[DocumentId],
                    [legacy].[SortOrder],
                    [legacy].[Description],
                    [legacy].[Quantity],
                    [legacy].[UnitPrice],
                    [legacy].[LineTotal],
                    ISNULL(NULLIF([legacy].[ConcurrencyStamp], N''), REPLACE(CONVERT(nvarchar(36), NEWID()), N'-', N'')),
                    ISNULL([legacy].[CreationTime], SYSUTCDATETIME()),
                    [legacy].[CreatorId],
                    [legacy].[LastModificationTime],
                    [legacy].[LastModifierId],
                    ISNULL([legacy].[IsDeleted], 0),
                    [legacy].[DeleterId],
                    [legacy].[DeletionTime]
                FROM [dbo].[CrmSalesDocumentItems_Legacy] AS [legacy]
                WHERE NOT EXISTS (
                    SELECT 1 FROM [dbo].[CrmSalesDocumentItems] AS [current]
                    WHERE [current].[Id] = [legacy].[Id]);
            END

            DROP TABLE IF EXISTS [dbo].[CrmSalesDocumentItems_Legacy];
            DROP TABLE IF EXISTS [dbo].[CrmSalesDocuments_Legacy];
            """,
            cancellationToken);
    }

    /// <summary>
    /// Adds columns that exist in the current model but not yet in the database.
    /// This keeps early feature tables compatible when new properties are added
    /// without a formal migration.
    /// </summary>
    private static async Task AddMissingColumnsAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var existingRows = await db.Database
            .SqlQueryRaw<TableColumnRow>(
                """
                SELECT [t].[name] AS [TableName], [c].[name] AS [ColumnName]
                FROM sys.tables AS [t]
                INNER JOIN sys.columns AS [c] ON [c].[object_id] = [t].[object_id]
                """)
            .ToListAsync(cancellationToken);

        var columnsByTable = existingRows
            .GroupBy(row => row.TableName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => row.ColumnName).ToHashSet(StringComparer.OrdinalIgnoreCase),
                StringComparer.OrdinalIgnoreCase);

        foreach (var entityType in db.Model.GetEntityTypes())
        {
            var table = entityType.GetTableName();
            if (string.IsNullOrWhiteSpace(table) ||
                !columnsByTable.TryGetValue(table, out var tableColumns))
            {
                continue;
            }

            foreach (var property in entityType.GetProperties())
            {
                var column = property.GetColumnName();
                if (string.IsNullOrWhiteSpace(column) || tableColumns.Contains(column))
                {
                    continue;
                }

                // Primary keys already exist on tables created by this model; adding an
                // identity/key column after the fact cannot be done safely.
                if (property.IsPrimaryKey())
                {
                    continue;
                }

                var columnType = property.GetColumnType();
                if (string.IsNullOrWhiteSpace(columnType))
                {
                    columnType = property.GetRelationalTypeMapping().StoreType;
                }

                var nullable = property.IsColumnNullable();
                var definition = new StringBuilder()
                    .Append('[').Append(column).Append("] ")
                    .Append(columnType);

                if (nullable)
                {
                    definition.Append(" NULL");
                }
                else
                {
                    definition.Append(" NOT NULL ");
                    definition.Append(GetDefaultClause(column, property));
                }

                var sql = $"""
                    IF OBJECT_ID(N'[dbo].[{table}]', N'U') IS NOT NULL
                       AND COL_LENGTH(N'dbo.{table}', N'{column}') IS NULL
                    BEGIN
                        ALTER TABLE [dbo].[{table}] ADD {definition};
                    END
                    """;

                await db.Database.ExecuteSqlRawAsync(sql, cancellationToken);
                tableColumns.Add(column);
            }
        }
    }

    private static string GetDefaultClause(string column, IReadOnlyProperty property)
    {
        if (string.Equals(column, "Currency", StringComparison.OrdinalIgnoreCase))
        {
            return "DEFAULT N'USD'";
        }

        var clrType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;

        if (clrType == typeof(string))
        {
            return "DEFAULT N''";
        }

        if (clrType == typeof(bool) || clrType.IsEnum ||
            clrType == typeof(byte) || clrType == typeof(sbyte) ||
            clrType == typeof(short) || clrType == typeof(ushort) ||
            clrType == typeof(int) || clrType == typeof(uint) ||
            clrType == typeof(long) || clrType == typeof(ulong) ||
            clrType == typeof(decimal) || clrType == typeof(float) ||
            clrType == typeof(double))
        {
            return "DEFAULT 0";
        }

        if (clrType == typeof(Guid))
        {
            return "DEFAULT NEWID()";
        }

        if (clrType == typeof(DateTime))
        {
            return "DEFAULT SYSUTCDATETIME()";
        }

        if (clrType == typeof(DateTimeOffset))
        {
            return "DEFAULT SYSDATETIMEOFFSET()";
        }

        if (clrType == typeof(TimeSpan) || clrType == typeof(TimeOnly))
        {
            return "DEFAULT '00:00:00'";
        }

        return "DEFAULT NULL";
    }

    private sealed class TableColumnRow
    {
        public string TableName { get; set; } = string.Empty;
        public string ColumnName { get; set; } = string.Empty;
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

    /// <summary>
    /// Brings the monthly target table from the original one-target-per-month
    /// shape to the current one-target-per-owner shape.
    /// </summary>
    private static async Task UpgradeMonthlyTargetsAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlRawAsync(
            """
            IF OBJECT_ID(N'[dbo].[CrmMonthlyTargets]', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.CrmMonthlyTargets', N'AssignedUserId') IS NULL
            BEGIN
                ALTER TABLE [dbo].[CrmMonthlyTargets] ADD [AssignedUserId] uniqueidentifier NULL;
            END
            """,
            cancellationToken);

        // Existing targets predate ownership. Give each one to a user in the
        // same tenant so the new non-null column can be enforced.
        await db.Database.ExecuteSqlRawAsync(
            """
            IF OBJECT_ID(N'[dbo].[CrmMonthlyTargets]', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.CrmMonthlyTargets', N'AssignedUserId') IS NOT NULL
            BEGIN
                UPDATE mt
                SET mt.[AssignedUserId] = (
                    SELECT TOP (1) u.[Id]
                    FROM [dbo].[Users] AS u
                    WHERE u.[TenantId] = mt.[TenantId]
                      AND u.[IsHost] = 0
                      AND u.[IsDeleted] = 0
                    ORDER BY u.[IsActive] DESC, u.[CreationTime], u.[Id])
                FROM [dbo].[CrmMonthlyTargets] AS mt
                WHERE mt.[AssignedUserId] IS NULL;
            END
            """,
            cancellationToken);

        // A tenant with targets but no users cannot own them. Drop only those
        // orphan rows so the ownership column can be made required.
        await db.Database.ExecuteSqlRawAsync(
            """
            IF OBJECT_ID(N'[dbo].[CrmMonthlyTargets]', N'U') IS NOT NULL
               AND EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE [object_id] = OBJECT_ID(N'[dbo].[CrmMonthlyTargets]')
                      AND [name] = N'AssignedUserId'
                      AND [is_nullable] = 1)
            BEGIN
                DELETE FROM [dbo].[CrmMonthlyTargets] WHERE [AssignedUserId] IS NULL;

                ALTER TABLE [dbo].[CrmMonthlyTargets]
                    ALTER COLUMN [AssignedUserId] uniqueidentifier NOT NULL;
            END
            """,
            cancellationToken);

        // Replace the old one-target-per-month index with the per-owner index.
        await db.Database.ExecuteSqlRawAsync(
            """
            IF OBJECT_ID(N'[dbo].[CrmMonthlyTargets]', N'U') IS NOT NULL
               AND EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE [name] = N'IX_CrmMonthlyTargets_TenantId_Year_Month'
                      AND [object_id] = OBJECT_ID(N'[dbo].[CrmMonthlyTargets]'))
            BEGIN
                DROP INDEX [IX_CrmMonthlyTargets_TenantId_Year_Month]
                    ON [dbo].[CrmMonthlyTargets];
            END

            IF OBJECT_ID(N'[dbo].[CrmMonthlyTargets]', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.CrmMonthlyTargets', N'IsDeleted') IS NOT NULL
               AND NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE [name] = N'IX_CrmMonthlyTargets_TenantId_Year_Month_AssignedUserId'
                      AND [object_id] = OBJECT_ID(N'[dbo].[CrmMonthlyTargets]'))
            BEGIN
                CREATE UNIQUE INDEX [IX_CrmMonthlyTargets_TenantId_Year_Month_AssignedUserId]
                    ON [dbo].[CrmMonthlyTargets]
                        ([TenantId], [Year], [Month], [AssignedUserId])
                    WHERE [IsDeleted] = 0;
            END

            IF OBJECT_ID(N'[dbo].[CrmMonthlyTargets]', N'U') IS NOT NULL
               AND NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE [name] = N'IX_CrmMonthlyTargets_AssignedUserId'
                      AND [object_id] = OBJECT_ID(N'[dbo].[CrmMonthlyTargets]'))
            BEGIN
                CREATE INDEX [IX_CrmMonthlyTargets_AssignedUserId]
                    ON [dbo].[CrmMonthlyTargets] ([AssignedUserId]);
            END
            """,
            cancellationToken);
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
