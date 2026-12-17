using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class CrmSalesDocumentsConfiguration : IEntityTypeConfiguration<CrmSalesDocuments>
{
    public void Configure(EntityTypeBuilder<CrmSalesDocuments> builder)
    {
        builder.ToTable("CrmSalesDocuments");

        builder.Property(x => x.DocumentNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CompanyName).HasMaxLength(200);
        builder.Property(x => x.CustomerEmail).HasMaxLength(256);
        builder.Property(x => x.CustomerPhone).HasMaxLength(40);
        builder.Property(x => x.CustomerAddress).HasMaxLength(500);
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.Property(x => x.Terms).HasMaxLength(4000);
        builder.Property(x => x.SentTo).HasMaxLength(256);

        builder.Property(x => x.Subtotal).HasPrecision(18, 2);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.TaxPercent).HasPrecision(5, 2);
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.Total).HasPrecision(18, 2);

        builder.HasIndex(x => new { x.TenantId, x.DocumentType, x.DocumentNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(x => new { x.TenantId, x.DocumentType, x.Status });
        builder.HasIndex(x => x.LeadId);

        builder.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.SalesDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CrmSalesDocumentItemsConfiguration : IEntityTypeConfiguration<CrmSalesDocumentItems>
{
    public void Configure(EntityTypeBuilder<CrmSalesDocumentItems> builder)
    {
        builder.ToTable("CrmSalesDocumentItems");

        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 2);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.LineTotal).HasPrecision(18, 2);

        builder.HasIndex(x => x.SalesDocumentId);
    }
}
