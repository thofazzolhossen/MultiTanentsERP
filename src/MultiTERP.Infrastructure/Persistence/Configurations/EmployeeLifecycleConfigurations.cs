using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class EmployeeTransferConfiguration : IEntityTypeConfiguration<EmployeeTransfer>
{
    public void Configure(EntityTypeBuilder<EmployeeTransfer> builder)
    {
        builder.ToTable("HrmEmployeeTransfers");
        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder.Property(x => x.Remarks).HasMaxLength(2000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasIndex(x => new { x.TenantId, x.TransferDate });

        builder.HasOne(x => x.Employee).WithMany()
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.FromBranch).WithMany()
            .HasForeignKey(x => x.FromBranchId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.ToBranch).WithMany()
            .HasForeignKey(x => x.ToBranchId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.FromDepartment).WithMany()
            .HasForeignKey(x => x.FromDepartmentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.ToDepartment).WithMany()
            .HasForeignKey(x => x.ToDepartmentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.FromSection).WithMany()
            .HasForeignKey(x => x.FromSectionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.ToSection).WithMany()
            .HasForeignKey(x => x.ToSectionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.FromDesignation).WithMany()
            .HasForeignKey(x => x.FromDesignationId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.ToDesignation).WithMany()
            .HasForeignKey(x => x.ToDesignationId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class EmployeePromotionConfiguration : IEntityTypeConfiguration<EmployeePromotion>
{
    public void Configure(EntityTypeBuilder<EmployeePromotion> builder)
    {
        builder.ToTable("HrmEmployeePromotions");
        builder.Property(x => x.PreviousSalary).HasPrecision(18, 2);
        builder.Property(x => x.NewSalary).HasPrecision(18, 2);
        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder.Property(x => x.Remarks).HasMaxLength(2000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasIndex(x => new { x.TenantId, x.EffectiveDate });

        builder.HasOne(x => x.Employee).WithMany()
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.FromDesignation).WithMany()
            .HasForeignKey(x => x.FromDesignationId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.ToDesignation).WithMany()
            .HasForeignKey(x => x.ToDesignationId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.FromJobGrade).WithMany()
            .HasForeignKey(x => x.FromJobGradeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.ToJobGrade).WithMany()
            .HasForeignKey(x => x.ToJobGradeId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class EmployeeTerminationConfiguration : IEntityTypeConfiguration<EmployeeTermination>
{
    public void Configure(EntityTypeBuilder<EmployeeTermination> builder)
    {
        builder.ToTable("HrmEmployeeTerminations");
        builder.Property(x => x.TerminationType).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder.Property(x => x.Remarks).HasMaxLength(2000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasIndex(x => new { x.TenantId, x.TerminationDate });

        builder.HasOne(x => x.Employee).WithMany()
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class EmployeeNomineeConfiguration : IEntityTypeConfiguration<EmployeeNominee>
{
    public void Configure(EntityTypeBuilder<EmployeeNominee> builder)
    {
        builder.ToTable("HrmEmployeeNominees");
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Relationship).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Gender).HasMaxLength(30);
        builder.Property(x => x.NationalId).HasMaxLength(60);
        builder.Property(x => x.Phone).HasMaxLength(40);
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.SharePercentage).HasPrecision(5, 2);
        builder.Property(x => x.PhotoPath).HasMaxLength(500);
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });

        builder.HasOne(x => x.Employee).WithMany()
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
    }
}
