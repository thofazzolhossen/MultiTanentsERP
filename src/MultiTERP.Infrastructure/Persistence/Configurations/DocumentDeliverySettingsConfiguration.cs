using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.Administration.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class DocumentDeliverySettingsConfiguration
    : IEntityTypeConfiguration<DocumentDeliverySettings>
{
    public void Configure(EntityTypeBuilder<DocumentDeliverySettings> builder)
    {
        builder.ToTable("DocumentDeliverySettings");

        builder.Property(x => x.EmailHost).HasMaxLength(255);
        builder.Property(x => x.EmailUserName).HasMaxLength(256);
        builder.Property(x => x.EmailPassword).HasMaxLength(512);
        builder.Property(x => x.EmailFromAddress).HasMaxLength(256);
        builder.Property(x => x.EmailFromName).HasMaxLength(128);

        builder.Property(x => x.WhatsAppPhoneNumberId).HasMaxLength(64);
        builder.Property(x => x.WhatsAppAccessToken).HasMaxLength(2048);
        builder.Property(x => x.WhatsAppApiVersion).HasMaxLength(16);

        builder.HasIndex(x => x.TenantId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}
