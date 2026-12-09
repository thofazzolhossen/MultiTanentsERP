using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class CustomerTypeConfiguration : IEntityTypeConfiguration<CustomerType>
{
    public void Configure(EntityTypeBuilder<CustomerType> builder)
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

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Email).HasMaxLength(200);
        builder.Property(c => c.Phone).HasMaxLength(60);
        builder.Property(c => c.Website).HasMaxLength(200);
        builder.Property(c => c.Industry).HasMaxLength(120);
        builder.Property(c => c.Notes).HasMaxLength(2000);

        builder.HasIndex(c => new { c.TenantId, c.Name });
    }
}

public sealed class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> builder)
    {
        builder.Property(c => c.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(c => c.LastName).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Email).HasMaxLength(200);
        builder.Property(c => c.Phone).HasMaxLength(60);
        builder.Property(c => c.JobTitle).HasMaxLength(120);

        builder.HasOne(c => c.Customer)
            .WithMany(customer => customer.Contacts)
            .HasForeignKey(c => c.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class LeadConfiguration : IEntityTypeConfiguration<Lead>
{
    public void Configure(EntityTypeBuilder<Lead> builder)
    {
        builder.Property(l => l.CompanyName).HasMaxLength(200).IsRequired();
        builder.Property(l => l.ContactName).HasMaxLength(160).IsRequired();
        builder.Property(l => l.Email).HasMaxLength(200);
        builder.Property(l => l.Phone).HasMaxLength(60);
        builder.Property(l => l.Notes).HasMaxLength(2000);
        builder.Property(l => l.EstimatedValue).HasPrecision(18, 2);
    }
}

public sealed class OpportunityConfiguration : IEntityTypeConfiguration<Opportunity>
{
    public void Configure(EntityTypeBuilder<Opportunity> builder)
    {
        builder.Property(o => o.Name).HasMaxLength(200).IsRequired();
        builder.Property(o => o.Notes).HasMaxLength(2000);
        builder.Property(o => o.Amount).HasPrecision(18, 2);

        builder.HasOne(o => o.Customer)
            .WithMany(c => c.Opportunities)
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
