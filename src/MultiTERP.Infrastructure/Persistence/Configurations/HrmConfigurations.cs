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

public sealed class SectionConfiguration : IEntityTypeConfiguration<Section>
{
    public void Configure(EntityTypeBuilder<Section> builder)
    {
        builder.ToTable("HrmSections");

        builder.Property(s => s.Name).HasMaxLength(160).IsRequired();
        builder.Property(s => s.Code).HasMaxLength(30).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(1000);

        builder.HasIndex(s => new { s.TenantId, s.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(s => new { s.TenantId, s.Name });

        builder.HasOne(s => s.Department)
            .WithMany(d => d.Sections)
            .HasForeignKey(s => s.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DesignationConfiguration : IEntityTypeConfiguration<Designation>
{
    public void Configure(EntityTypeBuilder<Designation> builder)
    {
        builder.ToTable("HrmDesignations");

        builder.Property(d => d.Name).HasMaxLength(160).IsRequired();
        builder.Property(d => d.Code).HasMaxLength(30).IsRequired();
        builder.Property(d => d.Description).HasMaxLength(1000);

        builder.HasIndex(d => new { d.TenantId, d.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(d => new { d.TenantId, d.Name });
    }
}

public sealed class JobGradeConfiguration : IEntityTypeConfiguration<JobGrade>
{
    public void Configure(EntityTypeBuilder<JobGrade> builder)
    {
        builder.ToTable("HrmJobGrades");

        builder.Property(g => g.Name).HasMaxLength(160).IsRequired();
        builder.Property(g => g.Code).HasMaxLength(30).IsRequired();
        builder.Property(g => g.Description).HasMaxLength(1000);

        builder.HasIndex(g => new { g.TenantId, g.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(g => new { g.TenantId, g.Name });
    }
}

public sealed class EmployeeTypeConfiguration : IEntityTypeConfiguration<EmployeeType>
{
    public void Configure(EntityTypeBuilder<EmployeeType> builder)
    {
        builder.ToTable("HrmEmployeeTypes");

        builder.Property(t => t.Name).HasMaxLength(160).IsRequired();
        builder.Property(t => t.Code).HasMaxLength(30).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(1000);

        builder.HasIndex(t => new { t.TenantId, t.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(t => new { t.TenantId, t.Name });
    }
}

public sealed class ShiftConfiguration : IEntityTypeConfiguration<Shift>
{
    public void Configure(EntityTypeBuilder<Shift> builder)
    {
        builder.ToTable("HrmShifts");

        builder.Property(s => s.Name).HasMaxLength(160).IsRequired();
        builder.Property(s => s.Code).HasMaxLength(30).IsRequired();
        builder.Property(s => s.StartTime).HasColumnType("time").IsRequired();
        builder.Property(s => s.EndTime).HasColumnType("time").IsRequired();
        builder.Property(s => s.Description).HasMaxLength(1000);

        builder.HasIndex(s => new { s.TenantId, s.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(s => new { s.TenantId, s.Name });
    }
}

public sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");

        builder.Property(e => e.EmployeeNo).HasMaxLength(40).IsRequired();
        builder.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.MiddleName).HasMaxLength(100);
        builder.Property(e => e.LastName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.PreferredName).HasMaxLength(100);
        builder.Property(e => e.Gender).HasMaxLength(30);
        builder.Property(e => e.MaritalStatus).HasMaxLength(30);
        builder.Property(e => e.BloodGroup).HasMaxLength(10);
        builder.Property(e => e.Nationality).HasMaxLength(100);
        builder.Property(e => e.Religion).HasMaxLength(100);
        builder.Property(e => e.NationalId).HasMaxLength(60);
        builder.Property(e => e.PassportNumber).HasMaxLength(60);

        builder.Property(e => e.Email).HasMaxLength(200).IsRequired();
        builder.Property(e => e.PersonalEmail).HasMaxLength(200);
        builder.Property(e => e.PhoneNumber).HasMaxLength(40);
        builder.Property(e => e.AlternatePhone).HasMaxLength(40);
        builder.Property(e => e.PresentAddress).HasMaxLength(300);
        builder.Property(e => e.PresentCity).HasMaxLength(120);
        builder.Property(e => e.PresentState).HasMaxLength(120);
        builder.Property(e => e.PresentPostalCode).HasMaxLength(30);
        builder.Property(e => e.PresentCountry).HasMaxLength(120);
        builder.Property(e => e.PermanentAddress).HasMaxLength(300);
        builder.Property(e => e.PermanentCity).HasMaxLength(120);
        builder.Property(e => e.PermanentState).HasMaxLength(120);
        builder.Property(e => e.PermanentPostalCode).HasMaxLength(30);
        builder.Property(e => e.PermanentCountry).HasMaxLength(120);
        builder.Property(e => e.WorkLocation).HasMaxLength(200);

        builder.Property(e => e.Designation).HasMaxLength(160);
        builder.Property(e => e.TerminationReason).HasMaxLength(1000);
        builder.Property(e => e.EmploymentStatus).HasMaxLength(40).IsRequired();
        builder.Property(e => e.MonthlySalary).HasPrecision(18, 2);
        builder.Property(e => e.PhotoPath).HasMaxLength(500);

        builder.Property(e => e.BankName).HasMaxLength(200);
        builder.Property(e => e.BankAccountTitle).HasMaxLength(200);
        builder.Property(e => e.BankAccountNumber).HasMaxLength(80);
        builder.Property(e => e.BankBranch).HasMaxLength(200);
        builder.Property(e => e.BankRoutingNumber).HasMaxLength(80);
        builder.Property(e => e.BankSwiftCode).HasMaxLength(40);
        builder.Property(e => e.BankIban).HasMaxLength(80);
        builder.Property(e => e.TaxIdentifier).HasMaxLength(100);
        builder.Property(e => e.SocialSecurityNumber).HasMaxLength(100);
        builder.Property(e => e.ProvidentFundNumber).HasMaxLength(100);
        builder.Property(e => e.PensionNumber).HasMaxLength(100);
        builder.Property(e => e.HealthInsuranceProvider).HasMaxLength(200);
        builder.Property(e => e.HealthInsurancePolicyNumber).HasMaxLength(100);
        builder.Property(e => e.Remarks).HasMaxLength(2000);

        builder.HasIndex(e => new { e.TenantId, e.EmployeeNo })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(e => new { e.TenantId, e.LastName, e.FirstName });
        builder.HasIndex(e => new { e.TenantId, e.DepartmentId });

        builder.HasOne(e => e.Department)
            .WithMany(d => d.Employees)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.Section)
            .WithMany()
            .HasForeignKey(e => e.SectionId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.DesignationRecord)
            .WithMany()
            .HasForeignKey(e => e.DesignationId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.JobGradeRecord)
            .WithMany()
            .HasForeignKey(e => e.JobGradeId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.EmployeeTypeRecord)
            .WithMany()
            .HasForeignKey(e => e.EmployeeTypeId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.ShiftRecord)
            .WithMany()
            .HasForeignKey(e => e.ShiftId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.Branch)
            .WithMany()
            .HasForeignKey(e => e.BranchId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.ReportingTo)
            .WithMany()
            .HasForeignKey(e => e.ReportingToId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class EmployeeEducationConfiguration : IEntityTypeConfiguration<EmployeeEducation>
{
    public void Configure(EntityTypeBuilder<EmployeeEducation> builder)
    {
        builder.ToTable("HrmEmployeeEducations");
        builder.Property(x => x.Qualification).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Institution).HasMaxLength(200);
        builder.Property(x => x.FieldOfStudy).HasMaxLength(160);
        builder.Property(x => x.Grade).HasMaxLength(60);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasOne(x => x.Employee).WithMany(e => e.Educations)
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class EmployeeAcademicRecordConfiguration : IEntityTypeConfiguration<EmployeeAcademicRecord>
{
    public void Configure(EntityTypeBuilder<EmployeeAcademicRecord> builder)
    {
        builder.ToTable("HrmEmployeeAcademicRecords");
        builder.Property(x => x.Examination).HasMaxLength(160).IsRequired();
        builder.Property(x => x.BoardOrUniversity).HasMaxLength(200);
        builder.Property(x => x.Institution).HasMaxLength(200);
        builder.Property(x => x.RollNumber).HasMaxLength(80);
        builder.Property(x => x.GradeOrPercentage).HasMaxLength(60);
        builder.Property(x => x.Subjects).HasMaxLength(500);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasOne(x => x.Employee).WithMany(e => e.AcademicRecords)
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class EmployeeEmploymentRecordConfiguration : IEntityTypeConfiguration<EmployeeEmploymentRecord>
{
    public void Configure(EntityTypeBuilder<EmployeeEmploymentRecord> builder)
    {
        builder.ToTable("HrmEmployeeEmploymentRecords");
        builder.Property(x => x.CompanyName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.JobTitle).HasMaxLength(160);
        builder.Property(x => x.Department).HasMaxLength(160);
        builder.Property(x => x.EmploymentType).HasMaxLength(80);
        builder.Property(x => x.Location).HasMaxLength(160);
        builder.Property(x => x.LastSalary).HasPrecision(18, 2);
        builder.Property(x => x.ReportingTo).HasMaxLength(160);
        builder.Property(x => x.ReasonForLeaving).HasMaxLength(1000);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasOne(x => x.Employee).WithMany(e => e.EmploymentRecords)
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class EmployeeParentConfiguration : IEntityTypeConfiguration<EmployeeParent>
{
    public void Configure(EntityTypeBuilder<EmployeeParent> builder)
    {
        builder.ToTable("HrmEmployeeParents");
        builder.Property(x => x.Relationship).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Occupation).HasMaxLength(160);
        builder.Property(x => x.Organization).HasMaxLength(200);
        builder.Property(x => x.Phone).HasMaxLength(40);
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.NationalId).HasMaxLength(60);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasOne(x => x.Employee).WithMany(e => e.Parents)
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class EmployeeJobResponsibilityConfiguration : IEntityTypeConfiguration<EmployeeJobResponsibility>
{
    public void Configure(EntityTypeBuilder<EmployeeJobResponsibility> builder)
    {
        builder.ToTable("HrmEmployeeJobResponsibilities");
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.Kpi).HasMaxLength(500);
        builder.Property(x => x.Priority).HasMaxLength(40);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasOne(x => x.Employee).WithMany(e => e.JobResponsibilities)
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class EmployeeSalaryDetailConfiguration : IEntityTypeConfiguration<EmployeeSalaryDetail>
{
    public void Configure(EntityTypeBuilder<EmployeeSalaryDetail> builder)
    {
        builder.ToTable("HrmEmployeeSalaryDetails");
        builder.Property(x => x.BasicSalary).HasPrecision(18, 2);
        builder.Property(x => x.HouseAllowance).HasPrecision(18, 2);
        builder.Property(x => x.MedicalAllowance).HasPrecision(18, 2);
        builder.Property(x => x.TransportAllowance).HasPrecision(18, 2);
        builder.Property(x => x.OtherAllowance).HasPrecision(18, 2);
        builder.Property(x => x.GrossSalary).HasPrecision(18, 2);
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.OtherDeductions).HasPrecision(18, 2);
        builder.Property(x => x.NetSalary).HasPrecision(18, 2);
        builder.Property(x => x.Currency).HasMaxLength(10).IsRequired();
        builder.Property(x => x.PayFrequency).HasMaxLength(40);
        builder.Property(x => x.PaymentMethod).HasMaxLength(60);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasOne(x => x.Employee).WithMany(e => e.SalaryDetails)
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class EmployeeChildConfiguration : IEntityTypeConfiguration<EmployeeChild>
{
    public void Configure(EntityTypeBuilder<EmployeeChild> builder)
    {
        builder.ToTable("HrmEmployeeChildren");
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Gender).HasMaxLength(30);
        builder.Property(x => x.SchoolOrOccupation).HasMaxLength(200);
        builder.Property(x => x.NationalId).HasMaxLength(60);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasOne(x => x.Employee).WithMany(e => e.Children)
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class EmployeeEmergencyContactConfiguration : IEntityTypeConfiguration<EmployeeEmergencyContact>
{
    public void Configure(EntityTypeBuilder<EmployeeEmergencyContact> builder)
    {
        builder.ToTable("HrmEmployeeEmergencyContacts");
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Relationship).HasMaxLength(60);
        builder.Property(x => x.Phone).HasMaxLength(40);
        builder.Property(x => x.AlternatePhone).HasMaxLength(40);
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasOne(x => x.Employee).WithMany(e => e.EmergencyContacts)
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class EmployeeFileConfiguration : IEntityTypeConfiguration<EmployeeFile>
{
    public void Configure(EntityTypeBuilder<EmployeeFile> builder)
    {
        builder.ToTable("HrmEmployeeFiles");
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.DocumentType).HasMaxLength(100);
        builder.Property(x => x.FileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(200).IsRequired();
        builder.Property(x => x.FileContent).HasColumnType("varbinary(max)").IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasOne(x => x.Employee).WithMany(e => e.Files)
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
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
