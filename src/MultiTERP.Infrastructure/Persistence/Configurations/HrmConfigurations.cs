using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.Property(d => d.Name).HasMaxLength(160).IsRequired();
        builder.Property(d => d.Code).HasMaxLength(30).IsRequired();
        builder.Property(d => d.Description).HasMaxLength(1000);

        builder.HasIndex(d => new { d.TenantId, d.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(d => new { d.TenantId, d.Name });
    }
}

public sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.Property(e => e.EmployeeNo).HasMaxLength(40).IsRequired();
        builder.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.LastName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Email).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Designation).HasMaxLength(120);
        builder.Property(e => e.MonthlySalary).HasPrecision(18, 2);

        builder.HasIndex(e => new { e.TenantId, e.EmployeeNo }).IsUnique();

        builder.HasOne(e => e.Department)
            .WithMany(d => d.Employees)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class CompanySetupConfiguration : IEntityTypeConfiguration<CompanySetup>
{
    public void Configure(EntityTypeBuilder<CompanySetup> builder)
    {
        builder.ToTable("HrmCompanySetups");

        builder.Property(c => c.CompanyName).HasMaxLength(200).IsRequired();
        builder.Property(c => c.LegalName).HasMaxLength(200);
        builder.Property(c => c.CompanyCode).HasMaxLength(50);
        builder.Property(c => c.Email).HasMaxLength(200);
        builder.Property(c => c.Phone).HasMaxLength(40);
        builder.Property(c => c.Website).HasMaxLength(300);
        builder.Property(c => c.AddressLine1).HasMaxLength(250);
        builder.Property(c => c.AddressLine2).HasMaxLength(250);
        builder.Property(c => c.City).HasMaxLength(120);
        builder.Property(c => c.State).HasMaxLength(120);
        builder.Property(c => c.PostalCode).HasMaxLength(30);
        builder.Property(c => c.Country).HasMaxLength(120);
        builder.Property(c => c.TaxIdentifier).HasMaxLength(60);
        builder.Property(c => c.CurrencyCode).HasMaxLength(10);

        builder.HasIndex(c => c.TenantId).IsUnique();
    }
}

public sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("HrmBranches");

        builder.Property(b => b.Name).HasMaxLength(160).IsRequired();
        builder.Property(b => b.Code).HasMaxLength(30).IsRequired();
        builder.Property(b => b.ContactPerson).HasMaxLength(120);
        builder.Property(b => b.Email).HasMaxLength(200);
        builder.Property(b => b.Phone).HasMaxLength(40);
        builder.Property(b => b.AddressLine1).HasMaxLength(250);
        builder.Property(b => b.AddressLine2).HasMaxLength(250);
        builder.Property(b => b.City).HasMaxLength(120);
        builder.Property(b => b.State).HasMaxLength(120);
        builder.Property(b => b.PostalCode).HasMaxLength(30);
        builder.Property(b => b.Country).HasMaxLength(120);

        builder.HasIndex(b => new { b.TenantId, b.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(b => new { b.TenantId, b.Name });
    }
}
