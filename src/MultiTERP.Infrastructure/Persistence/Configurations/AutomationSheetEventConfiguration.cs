using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.Automation.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class AutomationSheetEventConfiguration
    : IEntityTypeConfiguration<AutomationSheetEvent>
{
    public void Configure(EntityTypeBuilder<AutomationSheetEvent> builder)
    {
        builder.ToTable("AutomationSheetEvents");

        builder.Property(x => x.EventType).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(24).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(1000);
        builder.Property(x => x.LeadName).HasMaxLength(128);
        builder.Property(x => x.LeadEmail).HasMaxLength(256);
        builder.Property(x => x.Payload).HasMaxLength(4000);

        builder.HasIndex(x => new { x.TenantId, x.ReceivedAtUtc });
        builder.HasIndex(x => x.LeadId);
    }
}
