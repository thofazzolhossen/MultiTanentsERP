using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.Automation.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class AutomationFacebookMessageConfiguration
    : IEntityTypeConfiguration<AutomationFacebookMessage>
{
    public void Configure(EntityTypeBuilder<AutomationFacebookMessage> builder)
    {
        builder.ToTable("AutomationFacebookMessages");

        builder.Property(x => x.Direction).HasMaxLength(16).IsRequired();
        builder.Property(x => x.MessageType).HasMaxLength(24).IsRequired();
        builder.Property(x => x.Text).HasMaxLength(4000);
        builder.Property(x => x.ExternalMessageId).HasMaxLength(256).IsRequired();
        builder.Property(x => x.SenderId).HasMaxLength(128).IsRequired();
        builder.Property(x => x.AttachmentStoragePath).HasMaxLength(512);
        builder.Property(x => x.AttachmentRemoteUrl).HasMaxLength(2048);
        builder.Property(x => x.AttachmentFileName).HasMaxLength(256);
        builder.Property(x => x.AttachmentContentType).HasMaxLength(128);
        builder.Property(x => x.Status).HasMaxLength(24).IsRequired();
        builder.Property(x => x.ErrorMessage).HasMaxLength(1000);

        builder.HasIndex(x => new { x.ConversationId, x.MessageAtUtc });
        builder.HasIndex(x => new { x.ConnectionId, x.ExternalMessageId });
        builder.HasIndex(x => x.TenantId);
    }
}
