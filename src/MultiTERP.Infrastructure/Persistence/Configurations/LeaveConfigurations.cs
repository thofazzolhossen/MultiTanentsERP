using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class LeaveTypeConfiguration : IEntityTypeConfiguration<LeaveType>
{
    public void Configure(EntityTypeBuilder<LeaveType> builder)
    {
        builder.ToTable("HrmLeaveTypes");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.AnnualEntitlementDays).HasPrecision(8, 2);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class LeavePolicyConfiguration : IEntityTypeConfiguration<LeavePolicy>
{
    public void Configure(EntityTypeBuilder<LeavePolicy> builder)
    {
        builder.ToTable("HrmLeavePolicies");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.AnnualEntitlementDays).HasPrecision(8, 2);
        builder.Property(x => x.MaxCarryForwardDays).HasPrecision(8, 2);
        builder.Property(x => x.MaxEncashmentDays).HasPrecision(8, 2);
        builder.Property(x => x.MinimumBalanceAfterEncashment).HasPrecision(8, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
        builder.HasIndex(x => new { x.TenantId, x.LeaveTypeId });

        builder.HasOne(x => x.LeaveType)
            .WithMany()
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LeaveEntitlementConfiguration : IEntityTypeConfiguration<LeaveEntitlement>
{
    public void Configure(EntityTypeBuilder<LeaveEntitlement> builder)
    {
        builder.ToTable("HrmLeaveEntitlements");

        builder.Property(x => x.EntitledDays).HasPrecision(8, 2);
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.LeaveTypeId, x.LeaveYear })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.LeaveYear });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.LeaveType)
            .WithMany()
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LeaveOpeningBalanceConfiguration : IEntityTypeConfiguration<LeaveOpeningBalance>
{
    public void Configure(EntityTypeBuilder<LeaveOpeningBalance> builder)
    {
        builder.ToTable("HrmLeaveOpeningBalances");

        builder.Property(x => x.OpeningDays).HasPrecision(8, 2);
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.LeaveTypeId, x.LeaveYear })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.LeaveYear });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.LeaveType)
            .WithMany()
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LeaveApplicationConfiguration : IEntityTypeConfiguration<LeaveApplication>
{
    public void Configure(EntityTypeBuilder<LeaveApplication> builder)
    {
        builder.ToTable("HrmLeaveApplications");

        builder.Property(x => x.HalfDaySession).HasMaxLength(20);
        builder.Property(x => x.TotalDays).HasPrecision(8, 2);
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.SupportingDocumentName).HasMaxLength(260);
        builder.Property(x => x.SupportingDocumentPath).HasMaxLength(500);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ApproverRemarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.FromDate });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.LeaveType)
            .WithMany()
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.LeavePolicy)
            .WithMany()
            .HasForeignKey(x => x.LeavePolicyId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class LeaveApprovalConfiguration : IEntityTypeConfiguration<LeaveApproval>
{
    public void Configure(EntityTypeBuilder<LeaveApproval> builder)
    {
        builder.ToTable("HrmLeaveApprovals");

        builder.Property(x => x.Decision).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.LeaveApplicationId });

        builder.HasOne(x => x.LeaveApplication)
            .WithMany(x => x.Approvals)
            .HasForeignKey(x => x.LeaveApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class LeaveAdjustmentConfiguration : IEntityTypeConfiguration<LeaveAdjustment>
{
    public void Configure(EntityTypeBuilder<LeaveAdjustment> builder)
    {
        builder.ToTable("HrmLeaveAdjustments");

        builder.Property(x => x.AdjustmentDays).HasPrecision(8, 2);
        builder.Property(x => x.PreviousBalance).HasPrecision(8, 2);
        builder.Property(x => x.NewBalance).HasPrecision(8, 2);
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.LeaveYear });
        builder.HasIndex(x => new { x.TenantId, x.LeaveTypeId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.LeaveType)
            .WithMany()
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LeaveCarryForwardRuleConfiguration : IEntityTypeConfiguration<LeaveCarryForwardRule>
{
    public void Configure(EntityTypeBuilder<LeaveCarryForwardRule> builder)
    {
        builder.ToTable("HrmLeaveCarryForwardRules");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.MaxCarryForwardDays).HasPrecision(8, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
        builder.HasIndex(x => new { x.TenantId, x.LeaveTypeId });

        builder.HasOne(x => x.LeaveType)
            .WithMany()
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LeaveEncashmentRuleConfiguration : IEntityTypeConfiguration<LeaveEncashmentRule>
{
    public void Configure(EntityTypeBuilder<LeaveEncashmentRule> builder)
    {
        builder.ToTable("HrmLeaveEncashmentRules");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.MaxEncashmentDays).HasPrecision(8, 2);
        builder.Property(x => x.MinimumBalanceAfterEncashment).HasPrecision(8, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
        builder.HasIndex(x => new { x.TenantId, x.LeaveTypeId });

        builder.HasOne(x => x.LeaveType)
            .WithMany()
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LeaveYearSettingConfiguration : IEntityTypeConfiguration<LeaveYearSetting>
{
    public void Configure(EntityTypeBuilder<LeaveYearSetting> builder)
    {
        builder.ToTable("HrmLeaveYearSettings");

        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Year })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}

public sealed class LeaveDayTypeConfiguration : IEntityTypeConfiguration<LeaveDayType>
{
    public void Configure(EntityTypeBuilder<LeaveDayType> builder)
    {
        builder.ToTable("HrmLeaveDayTypes");

        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Session).HasMaxLength(20);
        builder.Property(x => x.DayValue).HasPrecision(8, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class LeaveReasonConfiguration : IEntityTypeConfiguration<LeaveReason>
{
    public void Configure(EntityTypeBuilder<LeaveReason> builder)
    {
        builder.ToTable("HrmLeaveReasons");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class LeaveSupportingDocumentConfiguration : IEntityTypeConfiguration<LeaveSupportingDocument>
{
    public void Configure(EntityTypeBuilder<LeaveSupportingDocument> builder)
    {
        builder.ToTable("HrmLeaveSupportingDocuments");

        builder.Property(x => x.DocumentName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.DocumentPath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.LeaveApplicationId });
        builder.HasIndex(x => new { x.TenantId, x.DocumentPath });

        builder.HasOne(x => x.LeaveApplication)
            .WithMany()
            .HasForeignKey(x => x.LeaveApplicationId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class LeaveApprovalLevelConfiguration : IEntityTypeConfiguration<LeaveApprovalLevel>
{
    public void Configure(EntityTypeBuilder<LeaveApprovalLevel> builder)
    {
        builder.ToTable("HrmLeaveApprovalLevels");

        builder.Property(x => x.ApproverRole).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.LeavePolicyId, x.LevelNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(x => x.LeavePolicy)
            .WithMany()
            .HasForeignKey(x => x.LeavePolicyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class LeaveBalanceAdjustmentConfiguration : IEntityTypeConfiguration<LeaveBalanceAdjustment>
{
    public void Configure(EntityTypeBuilder<LeaveBalanceAdjustment> builder)
    {
        builder.ToTable("HrmLeaveBalanceAdjustments");

        builder.Property(x => x.AdjustmentType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Days).HasPrecision(8, 2);
        builder.Property(x => x.PreviousBalance).HasPrecision(8, 2);
        builder.Property(x => x.NewBalance).HasPrecision(8, 2);
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.LeaveYear });
        builder.HasIndex(x => new { x.TenantId, x.LeaveTypeId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.LeaveType)
            .WithMany()
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LeaveManualCorrectionConfiguration : IEntityTypeConfiguration<LeaveManualCorrection>
{
    public void Configure(EntityTypeBuilder<LeaveManualCorrection> builder)
    {
        builder.ToTable("HrmLeaveManualCorrections");

        builder.Property(x => x.PreviousBalance).HasPrecision(8, 2);
        builder.Property(x => x.CorrectedBalance).HasPrecision(8, 2);
        builder.Property(x => x.AdjustmentDays).HasPrecision(8, 2);
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.LeaveYear });
        builder.HasIndex(x => new { x.TenantId, x.LeaveTypeId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.LeaveType)
            .WithMany()
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LeaveAdjustmentReasonConfiguration : IEntityTypeConfiguration<LeaveAdjustmentReason>
{
    public void Configure(EntityTypeBuilder<LeaveAdjustmentReason> builder)
    {
        builder.ToTable("HrmLeaveAdjustmentReasons");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.AdjustmentType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}
