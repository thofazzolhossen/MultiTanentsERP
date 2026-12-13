using Microsoft.EntityFrameworkCore;
using MultiTERP.Domain.Common;

namespace MultiTERP.Infrastructure.Persistence;

/// <summary>
/// Brings databases created before the audit refactor up to the shared
/// <see cref="AuditableEntity"/> schema. Fresh databases already have the
/// columns because <c>EnsureCreated</c> builds them from the current model,
/// so every step is a no-op there.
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

        var tables = db.Model.GetEntityTypes()
            .Where(t => typeof(AuditableEntity).IsAssignableFrom(t.ClrType))
            .Select(t => t.GetTableName())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var table in tables)
        {
            await RenameLegacyColumnsAsync(db, table!, cancellationToken);
            await AddMissingAuditColumnsAsync(db, table!, cancellationToken);
        }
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
