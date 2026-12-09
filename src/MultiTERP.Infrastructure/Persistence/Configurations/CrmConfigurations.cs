using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class CustomerTypesConfiguration : IEntityTypeConfiguration<CustomerTypes>
{
    public void Configure(EntityTypeBuilder<CustomerTypes> builder)
    {
        builder.ToTable("CrmCustomerTypes");

        builder.Property(x => x.Name).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(512);
        builder.Property(x => x.ExtraProperties).IsRequired();
        builder.Property(x => x.ConcurrencyStamp).HasMaxLength(40).IsRequired();
        builder.Property(x => x.CreationTime).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class LeadSourcesConfiguration : IEntityTypeConfiguration<LeadSources>
{
    public void Configure(EntityTypeBuilder<LeadSources> builder)
    {
        builder.ToTable("CrmLeadSources");

        builder.Property(x => x.Name).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(512);
        builder.Property(x => x.ExtraProperties).IsRequired();
        builder.Property(x => x.ConcurrencyStamp).HasMaxLength(40).IsRequired();
        builder.Property(x => x.CreationTime).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}
