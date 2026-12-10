using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class SalesPipelinesConfiguration : IEntityTypeConfiguration<SalesPipelines>
{
    public void Configure(EntityTypeBuilder<SalesPipelines> builder)
    {
        builder.ToTable("CRMSalesPipelines");

        builder.Property(x => x.Name).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(512);
        builder.Property(x => x.ExtraProperties).IsRequired();
        builder.Property(x => x.ConcurrencyStamp).HasMaxLength(40).IsRequired();
        builder.Property(x => x.CreationTime).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}
