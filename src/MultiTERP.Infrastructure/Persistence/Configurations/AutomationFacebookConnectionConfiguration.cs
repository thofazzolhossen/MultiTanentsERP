using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.Automation.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class AutomationFacebookConnectionConfiguration
    : IEntityTypeConfiguration<AutomationFacebookConnection>
{
    public void Configure(EntityTypeBuilder<AutomationFacebookConnection> builder)
    {
        builder.ToTable("AutomationFacebookConnections");

        builder.Property(x => x.PageId).HasMaxLength(64).IsRequired();
        builder.Property(x => x.PageName).HasMaxLength(256).IsRequired();
        builder.Property(x => x.PageAccessToken).HasMaxLength(2048);
        builder.Property(x => x.AppSecret).HasMaxLength(256);
        builder.Property(x => x.WebhookVerifyToken).HasMaxLength(128).IsRequired();
        builder.Property(x => x.LastError).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.PageId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => x.PageId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => x.WebhookVerifyToken);
    }
}
