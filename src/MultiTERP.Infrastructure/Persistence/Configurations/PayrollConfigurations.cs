using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class SalaryComponentConfiguration : IEntityTypeConfiguration<SalaryComponent>
{
    public void Configure(EntityTypeBuilder<SalaryComponent> builder)
    {
        builder.ToTable("HrmSalaryComponents");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.ComponentType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.CalculationType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.PercentageBase).HasMaxLength(20).IsRequired();
        builder.Property(x => x.DefaultAmount).HasPrecision(18, 2);
        builder.Property(x => x.Percentage).HasPrecision(8, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class SalaryStructureConfiguration : IEntityTypeConfiguration<SalaryStructure>
{
    public void Configure(EntityTypeBuilder<SalaryStructure> builder)
    {
        builder.ToTable("HrmSalaryStructures");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.PayFrequency).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SalaryStructureItemConfiguration : IEntityTypeConfiguration<SalaryStructureItem>
{
    public void Configure(EntityTypeBuilder<SalaryStructureItem> builder)
    {
        builder.ToTable("HrmSalaryStructureItems");

        builder.Property(x => x.CalculationType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.PercentageBase).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Percentage).HasPrecision(8, 2);

        builder.HasIndex(x => new { x.TenantId, x.SalaryStructureId });
        builder.HasIndex(x => new { x.TenantId, x.SalaryComponentId });

        builder.HasOne(x => x.SalaryStructure)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.SalaryStructureId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.SalaryComponent)
            .WithMany()
            .HasForeignKey(x => x.SalaryComponentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class EmployeeSalaryAssignmentConfiguration : IEntityTypeConfiguration<EmployeeSalaryAssignment>
{
    public void Configure(EntityTypeBuilder<EmployeeSalaryAssignment> builder)
    {
        builder.ToTable("HrmEmployeeSalaryAssignments");

        builder.Property(x => x.BasicSalary).HasPrecision(18, 2);
        builder.Property(x => x.GrossSalary).HasPrecision(18, 2);
        builder.Property(x => x.TotalDeductions).HasPrecision(18, 2);
        builder.Property(x => x.NetSalary).HasPrecision(18, 2);
        builder.Property(x => x.Currency).HasMaxLength(10).IsRequired();
        builder.Property(x => x.PayFrequency).HasMaxLength(20).IsRequired();
        builder.Property(x => x.PaymentMethod).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.EffectiveFrom });
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.SalaryStructure)
            .WithMany()
            .HasForeignKey(x => x.SalaryStructureId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PayrollPolicyRuleConfiguration : IEntityTypeConfiguration<PayrollPolicyRule>
{
    public void Configure(EntityTypeBuilder<PayrollPolicyRule> builder)
    {
        builder.ToTable("HrmPayrollPolicyRules");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.WorkingDaysPerMonth).HasPrecision(8, 2);
        builder.Property(x => x.WorkingHoursPerDay).HasPrecision(8, 2);
        builder.Property(x => x.LateGraceMinutes).HasPrecision(8, 2);
        builder.Property(x => x.LateDeductionAmount).HasPrecision(18, 2);
        builder.Property(x => x.OvertimeRateMultiplier).HasPrecision(8, 2);
        builder.Property(x => x.TaxPercentage).HasPrecision(8, 2);
        builder.Property(x => x.ProvidentFundEmployeePercent).HasPrecision(8, 2);
        builder.Property(x => x.ProvidentFundEmployerPercent).HasPrecision(8, 2);
        builder.Property(x => x.RoundOffMode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SalaryIncrementAdjustmentConfiguration : IEntityTypeConfiguration<SalaryIncrementAdjustment>
{
    public void Configure(EntityTypeBuilder<SalaryIncrementAdjustment> builder)
    {
        builder.ToTable("HrmSalaryIncrementAdjustments");

        builder.Property(x => x.AdjustmentType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.PreviousBasicSalary).HasPrecision(18, 2);
        builder.Property(x => x.NewBasicSalary).HasPrecision(18, 2);
        builder.Property(x => x.IncrementAmount).HasPrecision(18, 2);
        builder.Property(x => x.IncrementPercent).HasPrecision(8, 2);
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.EffectiveDate });
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BonusIncentiveEntryConfiguration : IEntityTypeConfiguration<BonusIncentiveEntry>
{
    public void Configure(EntityTypeBuilder<BonusIncentiveEntry> builder)
    {
        builder.ToTable("HrmBonusIncentiveEntries");

        builder.Property(x => x.EntryType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.PayYear, x.PayMonth });
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PayrollDeductionAdjustmentConfiguration : IEntityTypeConfiguration<PayrollDeductionAdjustment>
{
    public void Configure(EntityTypeBuilder<PayrollDeductionAdjustment> builder)
    {
        builder.ToTable("HrmPayrollDeductionAdjustments");

        builder.Property(x => x.DeductionType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.RecoveryMode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.PayYear, x.PayMonth });
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PayrollInputConfiguration : IEntityTypeConfiguration<PayrollInput>
{
    public void Configure(EntityTypeBuilder<PayrollInput> builder)
    {
        builder.ToTable("HrmPayrollInputs");

        builder.Property(x => x.WorkingDays).HasPrecision(8, 2);
        builder.Property(x => x.PresentDays).HasPrecision(8, 2);
        builder.Property(x => x.PaidLeaveDays).HasPrecision(8, 2);
        builder.Property(x => x.AbsentDays).HasPrecision(8, 2);
        builder.Property(x => x.OvertimeHours).HasPrecision(8, 2);
        builder.Property(x => x.Source).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.PayYear, x.PayMonth })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.PayYear, x.PayMonth });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PayrollRunConfiguration : IEntityTypeConfiguration<PayrollRun>
{
    public void Configure(EntityTypeBuilder<PayrollRun> builder)
    {
        builder.ToTable("HrmPayrollRuns");

        builder.Property(x => x.RunNo).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.PayFrequency).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.GrossTotal).HasPrecision(18, 2);
        builder.Property(x => x.DeductionTotal).HasPrecision(18, 2);
        builder.Property(x => x.NetTotal).HasPrecision(18, 2);
        builder.Property(x => x.EmployerCost).HasPrecision(18, 2);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.Property(x => x.ReviewRemarks).HasMaxLength(1000);
        builder.Property(x => x.ApprovalRemarks).HasMaxLength(1000);
        builder.Property(x => x.PaymentMethod).HasMaxLength(30);
        builder.Property(x => x.PaymentReference).HasMaxLength(100);

        builder.HasIndex(x => new { x.TenantId, x.RunNo })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.PayYear, x.PayMonth });
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PayrollRunLineConfiguration : IEntityTypeConfiguration<PayrollRunLine>
{
    public void Configure(EntityTypeBuilder<PayrollRunLine> builder)
    {
        builder.ToTable("HrmPayrollRunLines");

        builder.Property(x => x.EmployeeNo).HasMaxLength(40).IsRequired();
        builder.Property(x => x.EmployeeName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.DepartmentName).HasMaxLength(160);
        builder.Property(x => x.BranchName).HasMaxLength(160);
        builder.Property(x => x.DesignationName).HasMaxLength(160);
        builder.Property(x => x.BasicSalary).HasPrecision(18, 2);
        builder.Property(x => x.StructureGross).HasPrecision(18, 2);
        builder.Property(x => x.TotalEarnings).HasPrecision(18, 2);
        builder.Property(x => x.TotalDeductions).HasPrecision(18, 2);
        builder.Property(x => x.NetPay).HasPrecision(18, 2);
        builder.Property(x => x.WorkingDays).HasPrecision(8, 2);
        builder.Property(x => x.PresentDays).HasPrecision(8, 2);
        builder.Property(x => x.PaidLeaveDays).HasPrecision(8, 2);
        builder.Property(x => x.AbsentDays).HasPrecision(8, 2);
        builder.Property(x => x.OvertimeHours).HasPrecision(8, 2);
        builder.Property(x => x.OvertimeAmount).HasPrecision(18, 2);
        builder.Property(x => x.BonusAmount).HasPrecision(18, 2);
        builder.Property(x => x.LopAmount).HasPrecision(18, 2);
        builder.Property(x => x.OtherDeductionAmount).HasPrecision(18, 2);
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.ProvidentFundAmount).HasPrecision(18, 2);
        builder.Property(x => x.EmployerPfAmount).HasPrecision(18, 2);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.Property(x => x.EarningBreakdownJson).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.DeductionBreakdownJson).HasMaxLength(4000).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.PayrollRunId });
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });

        builder.HasOne(x => x.PayrollRun)
            .WithMany(x => x.Lines)
            .HasForeignKey(x => x.PayrollRunId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
