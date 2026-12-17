using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.Automation.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class AutomationFacebookConversationConfiguration
    : IEntityTypeConfiguration<AutomationFacebookConversation>
{
    public void Configure(EntityTypeBuilder<AutomationFacebookConversation> builder)
    {
        builder.ToTable("AutomationFacebookConversations");

        builder.Property(x => x.ParticipantId).HasMaxLength(128).IsRequired();
        builder.Property(x => x.ParticipantName).HasMaxLength(256).IsRequired();
        builder.Property(x => x.ParticipantPictureUrl).HasMaxLength(1024);
        builder.Property(x => x.LastMessagePreview).HasMaxLength(1000);
        builder.Property(x => x.LastMessageDirection).HasMaxLength(16);

        builder.HasIndex(x => new { x.ConnectionId, x.ParticipantId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.LastMessageAtUtc });
    }
}
