using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Infrastructure;
using MultiTERP.Infrastructure.Persistence;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class LegacySalesDocumentsUpgradeTests
{
    private const string Server = "(localdb)\\MSSQLLocalDB";

    [Fact]
    public async Task Legacy_sales_document_tables_are_upgraded_and_rows_migrated()
    {
        var databaseName = $"MultiTERP_LegacyUpgrade_{Guid.NewGuid():N}";
        var masterConnectionString =
            $"Server={Server};Database=master;Trusted_Connection=True;TrustServerCertificate=True";
        var databaseConnectionString =
            $"Server={Server};Database={databaseName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        try
        {
            await ExecuteSqlAsync(masterConnectionString, $"CREATE DATABASE [{databaseName}];");
            await ExecuteSqlAsync(databaseConnectionString, LegacySalesSchemaSql);

            var configuration = new ConfigurationManager
            {
                ["ConnectionStrings:Default"] = databaseConnectionString
            };

            var services = new ServiceCollection();
            services.AddSingleton<ICurrentUserService, HostCurrentUserService>();
            services.AddInfrastructure(configuration);

            await using var provider = services.BuildServiceProvider();
            await DatabaseInitializer.InitializeAsync(provider, seedDemoData: false);

            await using var connection = new SqlConnection(databaseConnectionString);
            await connection.OpenAsync();

            var documentColumns = await GetColumnsAsync(connection, "CrmSalesDocuments");
            Assert.Contains("Currency", documentColumns);
            Assert.Contains("CustomerEmail", documentColumns);
            Assert.Contains("CustomerPhone", documentColumns);
            Assert.Contains("CustomerAddress", documentColumns);
            Assert.Contains("TaxPercent", documentColumns);
            Assert.Contains("Total", documentColumns);
            Assert.Contains("SentAt", documentColumns);
            Assert.Contains("SentChannel", documentColumns);
            Assert.Contains("SentTo", documentColumns);
            Assert.DoesNotContain("CurrencyCode", documentColumns);
            Assert.DoesNotContain("LastSentTime", documentColumns);

            var itemColumns = await GetColumnsAsync(connection, "CrmSalesDocumentItems");
            Assert.Contains("SalesDocumentId", itemColumns);
            Assert.Contains("Position", itemColumns);
            Assert.DoesNotContain("DocumentId", itemColumns);
            Assert.DoesNotContain("SortOrder", itemColumns);

            Assert.False(await TableExistsAsync(connection, "CrmSalesDocuments_Legacy"));
            Assert.False(await TableExistsAsync(connection, "CrmSalesDocumentItems_Legacy"));

            await using (var command = connection.CreateCommand())
            {
                command.CommandText =
                    """
                    SELECT [DocumentNumber], [Title], [DocumentType], [Status],
                           [CustomerEmail], [CustomerPhone], [CustomerAddress],
                           [Currency], [TaxPercent], [Total], [SentAt], [SentChannel], [SentTo]
                    FROM [dbo].[CrmSalesDocuments]
                    WHERE [Id] = '11111111-1111-1111-1111-111111111111';
                    """;

                await using var reader = await command.ExecuteReaderAsync();
                Assert.True(await reader.ReadAsync());
                Assert.Equal("PROP-2025-0007", reader.GetString(0));
                Assert.Equal("Legacy proposal", reader.GetString(1));
                Assert.Equal(1, reader.GetInt32(2));
                Assert.Equal(1, reader.GetInt32(3));
                Assert.Equal("legacy@buyer.example", reader.GetString(4));
                Assert.Equal("+1 555 0199", reader.GetString(5));
                Assert.Equal("7 Legacy Way", reader.GetString(6));
                Assert.Equal("EUR", reader.GetString(7));
                Assert.Equal(12.5m, reader.GetDecimal(8));
                Assert.Equal(123.45m, reader.GetDecimal(9));
                Assert.Equal(new DateTime(2025, 11, 2, 10, 30, 0), reader.GetDateTime(10));
                Assert.Equal(2, reader.GetInt32(11));
                Assert.Equal("+1 555 0199", reader.GetString(12));
            }

            await using (var command = connection.CreateCommand())
            {
                command.CommandText =
                    """
                    SELECT [SalesDocumentId], [Position], [Description], [Quantity], [UnitPrice], [LineTotal]
                    FROM [dbo].[CrmSalesDocumentItems]
                    WHERE [Id] = '22222222-2222-2222-2222-222222222222';
                    """;

                await using var reader = await command.ExecuteReaderAsync();
                Assert.True(await reader.ReadAsync());
                Assert.Equal(
                    Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    reader.GetGuid(0));
                Assert.Equal(2, reader.GetInt32(1));
                Assert.Equal("Legacy line", reader.GetString(2));
                Assert.Equal(3m, reader.GetDecimal(3));
                Assert.Equal(20m, reader.GetDecimal(4));
                Assert.Equal(60m, reader.GetDecimal(5));
            }

            await using (var command = connection.CreateCommand())
            {
                command.CommandText =
                    """
                    SELECT COUNT(*)
                    FROM sys.indexes
                    WHERE [object_id] = OBJECT_ID(N'[dbo].[CrmSalesDocuments]')
                      AND [name] = N'IX_CrmSalesDocuments_TenantId_DocumentType_DocumentNumber';
                    """;
                Assert.Equal(1, Convert.ToInt32(await command.ExecuteScalarAsync()));
            }
        }
        finally
        {
            await ExecuteSqlAsync(
                masterConnectionString,
                $"""
                IF DB_ID(N'{databaseName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{databaseName}];
                END
                """);
        }
    }

    private static async Task<HashSet<string>> GetColumnsAsync(
        SqlConnection connection,
        string tableName)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT [c].[name]
            FROM sys.columns AS [c]
            WHERE [c].[object_id] = OBJECT_ID(@table);
            """;
        command.Parameters.AddWithValue("@table", "dbo." + tableName);

        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            columns.Add(reader.GetString(0));
        }

        return columns;
    }

    private static async Task<bool> TableExistsAsync(SqlConnection connection, string tableName)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT OBJECT_ID(@table, N'U');";
        command.Parameters.AddWithValue("@table", "dbo." + tableName);
        var result = await command.ExecuteScalarAsync();
        return result is not null && result != DBNull.Value;
    }

    private static async Task ExecuteSqlAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private const string LegacySalesSchemaSql =
        """
        CREATE TABLE [dbo].[CrmSalesDocuments](
            [Id] uniqueidentifier NOT NULL PRIMARY KEY,
            [TenantId] uniqueidentifier NULL,
            [DocumentType] nvarchar(48) NOT NULL,
            [DocumentNumber] nvarchar(64) NOT NULL,
            [LeadId] uniqueidentifier NULL,
            [Title] nvarchar(320) NOT NULL,
            [CustomerName] nvarchar(256) NOT NULL,
            [CompanyName] nvarchar(256) NOT NULL,
            [Email] nvarchar(512) NOT NULL,
            [Phone] nvarchar(64) NOT NULL,
            [BillingAddress] nvarchar(1024) NULL,
            [IssueDate] datetime2 NOT NULL,
            [ValidUntil] datetime2 NOT NULL,
            [CurrencyCode] nvarchar(6) NOT NULL,
            [Subtotal] decimal(18,2) NOT NULL,
            [DiscountAmount] decimal(18,2) NOT NULL,
            [TaxRatePercent] decimal(5,2) NOT NULL,
            [TaxAmount] decimal(18,2) NOT NULL,
            [TotalAmount] decimal(18,2) NOT NULL,
            [Status] nvarchar(48) NOT NULL,
            [Notes] nvarchar(4000) NULL,
            [Terms] nvarchar(3000) NULL,
            [LastSentChannel] nvarchar(48) NULL,
            [LastSentTime] datetime2 NULL,
            [LastSentTo] nvarchar(512) NULL,
            [ConcurrencyStamp] nvarchar(80) NOT NULL,
            [CreationTime] datetime2 NOT NULL,
            [CreatorId] uniqueidentifier NULL,
            [LastModificationTime] datetime2 NULL,
            [LastModifierId] uniqueidentifier NULL,
            [IsDeleted] bit NOT NULL,
            [DeleterId] uniqueidentifier NULL,
            [DeletionTime] datetime2 NULL);

        CREATE TABLE [dbo].[CrmSalesDocumentItems](
            [Id] uniqueidentifier NOT NULL PRIMARY KEY,
            [TenantId] uniqueidentifier NULL,
            [DocumentId] uniqueidentifier NOT NULL,
            [Description] nvarchar(512) NOT NULL,
            [Details] nvarchar(1024) NULL,
            [Quantity] decimal(18,2) NOT NULL,
            [UnitPrice] decimal(18,2) NOT NULL,
            [LineTotal] decimal(18,2) NOT NULL,
            [SortOrder] int NOT NULL,
            [ConcurrencyStamp] nvarchar(80) NOT NULL,
            [CreationTime] datetime2 NOT NULL,
            [CreatorId] uniqueidentifier NULL,
            [LastModificationTime] datetime2 NULL,
            [LastModifierId] uniqueidentifier NULL,
            [IsDeleted] bit NOT NULL,
            [DeleterId] uniqueidentifier NULL,
            [DeletionTime] datetime2 NULL,
            CONSTRAINT [FK_CrmSalesDocumentItems_CrmSalesDocuments_DocumentId]
                FOREIGN KEY ([DocumentId]) REFERENCES [dbo].[CrmSalesDocuments]([Id]));

        INSERT INTO [dbo].[CrmSalesDocuments]
            ([Id], [TenantId], [DocumentType], [DocumentNumber], [Title], [CustomerName],
             [CompanyName], [Email], [Phone], [BillingAddress], [IssueDate], [ValidUntil],
             [CurrencyCode], [Subtotal], [DiscountAmount], [TaxRatePercent], [TaxAmount],
             [TotalAmount], [Status], [Notes], [Terms], [LastSentChannel], [LastSentTime],
             [LastSentTo], [ConcurrencyStamp], [CreationTime], [IsDeleted])
        VALUES
            ('11111111-1111-1111-1111-111111111111', NULL, N'Proposal', N'PROP-2025-0007',
             N'Legacy proposal', N'Legacy Customer', N'Legacy Co', N'legacy@buyer.example',
             N'+1 555 0199', N'7 Legacy Way', '2025-11-01', '2025-11-30', N'EUR',
             60, 0, 12.5, 7.5, 123.45, N'Sent', N'Old notes', N'Old terms',
             N'WhatsApp', '2025-11-02T10:30:00', N'+1 555 0199', N'stamp', '2025-11-01', 0);

        INSERT INTO [dbo].[CrmSalesDocumentItems]
            ([Id], [TenantId], [DocumentId], [Description], [Details], [Quantity],
             [UnitPrice], [LineTotal], [SortOrder], [ConcurrencyStamp], [CreationTime], [IsDeleted])
        VALUES
            ('22222222-2222-2222-2222-222222222222', NULL,
             '11111111-1111-1111-1111-111111111111', N'Legacy line', N'Old detail',
             3, 20, 60, 2, N'stamp2', '2025-11-01', 0);
        """;

    private sealed class HostCurrentUserService : ICurrentUserService
    {
        public Guid? UserId => null;
        public string? UserName => null;
        public string? DisplayName => null;
        public Guid? TenantId => null;
        public string? TenantSlug => null;
        public bool IsHost => true;
        public bool IsAuthenticated => false;
    }
}
