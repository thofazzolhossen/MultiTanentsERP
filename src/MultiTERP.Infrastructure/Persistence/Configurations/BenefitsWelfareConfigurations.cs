using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class EmployeeBenefitAssignmentConfiguration : IEntityTypeConfiguration<EmployeeBenefitAssignment>
{
    public void Configure(EntityTypeBuilder<EmployeeBenefitAssignment> builder)
    {
        builder.ToTable("HrmEmployeeBenefitAssignments");

        builder.Property(x => x.BenefitName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.BenefitCode).HasMaxLength(30).IsRequired();
        builder.Property(x => x.BenefitType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.EmployerContribution).HasPrecision(18, 2);
        builder.Property(x => x.EmployeeContribution).HasPrecision(18, 2);
        builder.Property(x => x.CoverageAmount).HasPrecision(18, 2);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.BenefitCode })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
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

public sealed class BonusSetupConfiguration : IEntityTypeConfiguration<BonusSetup>
{
    public void Configure(EntityTypeBuilder<BonusSetup> builder)
    {
        builder.ToTable("HrmBonusSetups");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.BonusType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.CalculationType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Percentage).HasPrecision(8, 2);
        builder.Property(x => x.PercentageBase).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class FestivalBonusEntryConfiguration : IEntityTypeConfiguration<FestivalBonusEntry>
{
    public void Configure(EntityTypeBuilder<FestivalBonusEntry> builder)
    {
        builder.ToTable("HrmFestivalBonusEntries");

        builder.Property(x => x.FestivalName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.BasicSalary).HasPrecision(18, 2);
        builder.Property(x => x.BonusAmount).HasPrecision(18, 2);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.FestivalName, x.BonusYear })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.BonusYear });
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
        builder.HasOne(x => x.BonusSetup)
            .WithMany()
            .HasForeignKey(x => x.BonusSetupId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ProvidentFundSetupConfiguration : IEntityTypeConfiguration<ProvidentFundSetup>
{
    public void Configure(EntityTypeBuilder<ProvidentFundSetup> builder)
    {
        builder.ToTable("HrmProvidentFundSetups");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.EmployeeContributionPercent).HasPrecision(8, 2);
        builder.Property(x => x.EmployerContributionPercent).HasPrecision(8, 2);
        builder.Property(x => x.ContributionBase).HasMaxLength(30).IsRequired();
        builder.Property(x => x.InterestRatePercent).HasPrecision(8, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class EmployeePfContributionConfiguration : IEntityTypeConfiguration<EmployeePfContribution>
{
    public void Configure(EntityTypeBuilder<EmployeePfContribution> builder)
    {
        builder.ToTable("HrmEmployeePfContributions");

        builder.Property(x => x.BasicSalary).HasPrecision(18, 2);
        builder.Property(x => x.EmployeeContribution).HasPrecision(18, 2);
        builder.Property(x => x.EmployerContribution).HasPrecision(18, 2);
        builder.Property(x => x.InterestAmount).HasPrecision(18, 2);
        builder.Property(x => x.TotalContribution).HasPrecision(18, 2);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.PayYear, x.PayMonth })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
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
        builder.HasOne(x => x.ProvidentFundSetup)
            .WithMany()
            .HasForeignKey(x => x.ProvidentFundSetupId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GratuityPolicySetupConfiguration : IEntityTypeConfiguration<GratuityPolicySetup>
{
    public void Configure(EntityTypeBuilder<GratuityPolicySetup> builder)
    {
        builder.ToTable("HrmGratuityPolicySetups");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.GratuityDaysPerYear).HasPrecision(8, 2);
        builder.Property(x => x.WorkingDaysPerMonth).HasPrecision(8, 2);
        builder.Property(x => x.EligibilityYears).HasPrecision(8, 2);
        builder.Property(x => x.MaximumAmount).HasPrecision(18, 2);
        builder.Property(x => x.CalculationBase).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class GratuityCalculationConfiguration : IEntityTypeConfiguration<GratuityCalculation>
{
    public void Configure(EntityTypeBuilder<GratuityCalculation> builder)
    {
        builder.ToTable("HrmGratuityCalculations");

        builder.Property(x => x.YearsOfService).HasPrecision(8, 2);
        builder.Property(x => x.LastBasicSalary).HasPrecision(18, 2);
        builder.Property(x => x.GratuityAmount).HasPrecision(18, 2);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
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
        builder.HasOne(x => x.GratuityPolicySetup)
            .WithMany()
            .HasForeignKey(x => x.GratuityPolicySetupId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GratuitySettlementConfiguration : IEntityTypeConfiguration<GratuitySettlement>
{
    public void Configure(EntityTypeBuilder<GratuitySettlement> builder)
    {
        builder.ToTable("HrmGratuitySettlements");

        builder.Property(x => x.SettledAmount).HasPrecision(18, 2);
        builder.Property(x => x.PaymentMethod).HasMaxLength(30).IsRequired();
        builder.Property(x => x.ReferenceNo).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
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
        builder.HasOne(x => x.GratuityCalculation)
            .WithMany()
            .HasForeignKey(x => x.GratuityCalculationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class EmployeeLoanApplicationConfiguration : IEntityTypeConfiguration<EmployeeLoanApplication>
{
    public void Configure(EntityTypeBuilder<EmployeeLoanApplication> builder)
    {
        builder.ToTable("HrmEmployeeLoanApplications");

        builder.Property(x => x.LoanNo).HasMaxLength(40).IsRequired();
        builder.Property(x => x.LoanType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.LoanAmount).HasPrecision(18, 2);
        builder.Property(x => x.MonthlyInstallment).HasPrecision(18, 2);
        builder.Property(x => x.InterestRatePercent).HasPrecision(8, 2);
        builder.Property(x => x.Purpose).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ApprovalRemarks).HasMaxLength(1000);
        builder.Property(x => x.PaymentMethod).HasMaxLength(30);
        builder.Property(x => x.DisbursementReference).HasMaxLength(100);
        builder.Property(x => x.TotalRecovered).HasPrecision(18, 2);
        builder.Property(x => x.OutstandingAmount).HasPrecision(18, 2);
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.LoanNo })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });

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

public sealed class EmployeeLoanRecoveryConfiguration : IEntityTypeConfiguration<EmployeeLoanRecovery>
{
    public void Configure(EntityTypeBuilder<EmployeeLoanRecovery> builder)
    {
        builder.ToTable("HrmEmployeeLoanRecoveries");

        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Mode).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeLoanApplicationId });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });

        builder.HasOne(x => x.LoanApplication)
            .WithMany(x => x.Recoveries)
            .HasForeignKey(x => x.EmployeeLoanApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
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

public sealed class InsurancePolicySetupConfiguration : IEntityTypeConfiguration<InsurancePolicySetup>
{
    public void Configure(EntityTypeBuilder<InsurancePolicySetup> builder)
    {
        builder.ToTable("HrmInsurancePolicySetups");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.PolicyType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.ProviderName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.CoverageAmount).HasPrecision(18, 2);
        builder.Property(x => x.AnnualPremium).HasPrecision(18, 2);
        builder.Property(x => x.EmployeeContribution).HasPrecision(18, 2);
        builder.Property(x => x.EmployerContribution).HasPrecision(18, 2);
        builder.Property(x => x.ClaimLimit).HasPrecision(18, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class EmployeeInsuranceEnrollmentConfiguration : IEntityTypeConfiguration<EmployeeInsuranceEnrollment>
{
    public void Configure(EntityTypeBuilder<EmployeeInsuranceEnrollment> builder)
    {
        builder.ToTable("HrmEmployeeInsuranceEnrollments");

        builder.Property(x => x.EnrollmentNo).HasMaxLength(40).IsRequired();
        builder.Property(x => x.CoverageAmount).HasPrecision(18, 2);
        builder.Property(x => x.EmployeeContribution).HasPrecision(18, 2);
        builder.Property(x => x.EmployerContribution).HasPrecision(18, 2);
        builder.Property(x => x.NomineeName).HasMaxLength(120);
        builder.Property(x => x.NomineeRelation).HasMaxLength(60);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EnrollmentNo })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.InsurancePolicySetupId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.InsurancePolicySetup)
            .WithMany()
            .HasForeignKey(x => x.InsurancePolicySetupId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class InsuranceClaimConfiguration : IEntityTypeConfiguration<InsuranceClaim>
{
    public void Configure(EntityTypeBuilder<InsuranceClaim> builder)
    {
        builder.ToTable("HrmInsuranceClaims");

        builder.Property(x => x.ClaimNo).HasMaxLength(40).IsRequired();
        builder.Property(x => x.ClaimType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.ProviderName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Diagnosis).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ClaimAmount).HasPrecision(18, 2);
        builder.Property(x => x.ApprovedAmount).HasPrecision(18, 2);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ApprovalRemarks).HasMaxLength(1000);
        builder.Property(x => x.SettlementReference).HasMaxLength(100);
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.ClaimNo })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.EmployeeInsuranceEnrollment)
            .WithMany()
            .HasForeignKey(x => x.EmployeeInsuranceEnrollmentId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.InsurancePolicySetup)
            .WithMany()
            .HasForeignKey(x => x.InsurancePolicySetupId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class MedicalBenefitSetupConfiguration : IEntityTypeConfiguration<MedicalBenefitSetup>
{
    public void Configure(EntityTypeBuilder<MedicalBenefitSetup> builder)
    {
        builder.ToTable("HrmMedicalBenefitSetups");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.BenefitType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.AnnualLimit).HasPrecision(18, 2);
        builder.Property(x => x.PerVisitLimit).HasPrecision(18, 2);
        builder.Property(x => x.CoveragePercent).HasPrecision(8, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class MedicalClaimEntryConfiguration : IEntityTypeConfiguration<MedicalClaimEntry>
{
    public void Configure(EntityTypeBuilder<MedicalClaimEntry> builder)
    {
        builder.ToTable("HrmMedicalClaimEntries");

        builder.Property(x => x.ClaimNo).HasMaxLength(40).IsRequired();
        builder.Property(x => x.ClaimType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.ProviderName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Diagnosis).HasMaxLength(500).IsRequired();
        builder.Property(x => x.PatientName).HasMaxLength(120);
        builder.Property(x => x.ClaimAmount).HasPrecision(18, 2);
        builder.Property(x => x.ApprovedAmount).HasPrecision(18, 2);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ApprovalRemarks).HasMaxLength(1000);
        builder.Property(x => x.PaymentReference).HasMaxLength(100);
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.ClaimNo })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.MedicalBenefitSetup)
            .WithMany()
            .HasForeignKey(x => x.MedicalBenefitSetupId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class WelfareFundSetupConfiguration : IEntityTypeConfiguration<WelfareFundSetup>
{
    public void Configure(EntityTypeBuilder<WelfareFundSetup> builder)
    {
        builder.ToTable("HrmWelfareFundSetups");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.FundType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.MonthlyEmployeeContribution).HasPrecision(18, 2);
        builder.Property(x => x.MonthlyEmployerContribution).HasPrecision(18, 2);
        builder.Property(x => x.OpeningBalance).HasPrecision(18, 2);
        builder.Property(x => x.MaximumAssistanceAmount).HasPrecision(18, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class EmployeeWelfareRequestConfiguration : IEntityTypeConfiguration<EmployeeWelfareRequest>
{
    public void Configure(EntityTypeBuilder<EmployeeWelfareRequest> builder)
    {
        builder.ToTable("HrmEmployeeWelfareRequests");

        builder.Property(x => x.RequestNo).HasMaxLength(40).IsRequired();
        builder.Property(x => x.AssistanceType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.RequestedAmount).HasPrecision(18, 2);
        builder.Property(x => x.ApprovedAmount).HasPrecision(18, 2);
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ApprovalRemarks).HasMaxLength(1000);
        builder.Property(x => x.PaymentMethod).HasMaxLength(30);
        builder.Property(x => x.PaymentReference).HasMaxLength(100);
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.RequestNo })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.WelfareFundSetup)
            .WithMany()
            .HasForeignKey(x => x.WelfareFundSetupId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
