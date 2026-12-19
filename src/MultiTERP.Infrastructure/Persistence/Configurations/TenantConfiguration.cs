using MultiTERP.Domain.Administration.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.Property(t => t.Name).HasMaxLength(160).IsRequired();
        builder.Property(t => t.Slug).HasMaxLength(60).IsRequired();
        builder.Property(t => t.Plan).HasMaxLength(60);
        builder.Property(t => t.ConnectionString).HasMaxLength(1000);
        builder.Property(t => t.LogoPath).HasMaxLength(500);

        builder.HasIndex(t => t.Slug).IsUnique();
    }
}
