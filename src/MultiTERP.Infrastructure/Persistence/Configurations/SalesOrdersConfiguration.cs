using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.Sales.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class SalesOrdersConfiguration : IEntityTypeConfiguration<SalesOrders>
{
    public void Configure(EntityTypeBuilder<SalesOrders> builder)
    {
        builder.ToTable("SalesOrders");

        builder.Property(x => x.OrderNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.QuotationNumber).HasMaxLength(40);
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CompanyName).HasMaxLength(200);
        builder.Property(x => x.CustomerEmail).HasMaxLength(256);
        builder.Property(x => x.CustomerPhone).HasMaxLength(40);
        builder.Property(x => x.CustomerAddress).HasMaxLength(500);
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.Property(x => x.Terms).HasMaxLength(4000);

        builder.Property(x => x.Subtotal).HasPrecision(18, 2);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.TaxPercent).HasPrecision(5, 2);
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.Total).HasPrecision(18, 2);
        builder.Property(x => x.InvoicedSubtotal).HasPrecision(18, 2);
        builder.Property(x => x.InvoicedDiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.InvoicedTaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.InvoicedTotal).HasPrecision(18, 2);

        builder.HasIndex(x => new { x.TenantId, x.OrderNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => x.QuotationId);

        builder.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.SalesOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Invoices)
            .WithOne()
            .HasForeignKey(x => x.SalesOrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SalesOrderItemsConfiguration : IEntityTypeConfiguration<SalesOrderItems>
{
    public void Configure(EntityTypeBuilder<SalesOrderItems> builder)
    {
        builder.ToTable("SalesOrderItems");

        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 2);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.LineTotal).HasPrecision(18, 2);
        builder.Property(x => x.InvoicedQuantity).HasPrecision(18, 2);
        builder.Property(x => x.InvoicedAmount).HasPrecision(18, 2);

        builder.HasIndex(x => x.SalesOrderId);
    }
}

public sealed class SalesInvoicesConfiguration : IEntityTypeConfiguration<SalesInvoices>
{
    public void Configure(EntityTypeBuilder<SalesInvoices> builder)
    {
        builder.ToTable("SalesInvoices");

        builder.Property(x => x.InvoiceNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.SalesOrderNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(2000);

        builder.Property(x => x.Subtotal).HasPrecision(18, 2);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.TaxPercent).HasPrecision(5, 2);
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.Total).HasPrecision(18, 2);

        builder.HasIndex(x => new { x.TenantId, x.InvoiceNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => x.SalesOrderId);

        builder.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.SalesInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class SalesInvoiceItemsConfiguration : IEntityTypeConfiguration<SalesInvoiceItems>
{
    public void Configure(EntityTypeBuilder<SalesInvoiceItems> builder)
    {
        builder.ToTable("SalesInvoiceItems");

        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 2);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.LineTotal).HasPrecision(18, 2);

        builder.HasIndex(x => x.SalesInvoiceId);
        builder.HasIndex(x => x.SalesOrderItemId);
    }
}

public sealed class CustomerCollectionsConfiguration : IEntityTypeConfiguration<CustomerCollections>
{
    public void Configure(EntityTypeBuilder<CustomerCollections> builder)
    {
        builder.ToTable("CustomerCollections");

        builder.Property(x => x.CollectionNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CompanyName).HasMaxLength(200);
        builder.Property(x => x.CustomerEmail).HasMaxLength(256);
        builder.Property(x => x.CustomerPhone).HasMaxLength(40);
        builder.Property(x => x.CustomerAddress).HasMaxLength(500);
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.PaymentMethod).HasMaxLength(60);
        builder.Property(x => x.Reference).HasMaxLength(100);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Notes).HasMaxLength(2000);

        builder.HasIndex(x => new { x.TenantId, x.CollectionNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.CollectionDate });

        builder.HasMany(x => x.Allocations)
            .WithOne()
            .HasForeignKey(x => x.CustomerCollectionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CustomerCollectionAllocationsConfiguration : IEntityTypeConfiguration<CustomerCollectionAllocations>
{
    public void Configure(EntityTypeBuilder<CustomerCollectionAllocations> builder)
    {
        builder.ToTable("CustomerCollectionAllocations");

        builder.Property(x => x.InvoiceNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.AllocatedAmount).HasPrecision(18, 2);

        builder.HasIndex(x => x.CustomerCollectionId);
        builder.HasIndex(x => x.SalesInvoiceId);
        builder.HasIndex(x => x.SalesOrderId);
        builder.HasIndex(x => new { x.TenantId, x.SalesInvoiceId });
    }
}
