using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.Automation.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class AutomationSheetConnectionConfiguration
    : IEntityTypeConfiguration<AutomationSheetConnection>
{
    public void Configure(EntityTypeBuilder<AutomationSheetConnection> builder)
    {
        builder.ToTable("AutomationSheetConnections");

        builder.Property(x => x.SheetName).HasMaxLength(128).IsRequired();
        builder.Property(x => x.SpreadsheetUrl).HasMaxLength(512);
        builder.Property(x => x.LeadTabName).HasMaxLength(128).IsRequired();
        builder.Property(x => x.PublicBaseUrl).HasMaxLength(512);
        builder.Property(x => x.ApiKeyHash).HasMaxLength(64);
        builder.Property(x => x.ApiKeyPrefix).HasMaxLength(24);

        builder.HasIndex(x => x.TenantId).IsUnique();
        builder.HasIndex(x => x.ApiKeyHash);
    }
}
