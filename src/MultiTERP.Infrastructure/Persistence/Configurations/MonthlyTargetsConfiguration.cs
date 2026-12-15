using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class MonthlyTargetsConfiguration : IEntityTypeConfiguration<MonthlyTargets>
{
    public void Configure(EntityTypeBuilder<MonthlyTargets> builder)
    {
        builder.ToTable("CrmMonthlyTargets");

        builder.Property(x => x.TargetAmount).HasPrecision(18, 2);
        builder.Property(x => x.Notes).HasMaxLength(512);

        // One active target per tenant, month and owner; soft-deleted rows may
        // share the same slot because the filter only applies to live rows.
        builder.HasIndex(x => new { x.TenantId, x.Year, x.Month, x.AssignedUserId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(x => x.AssignedUserId);
    }
}
