using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class AttendancePolicyConfiguration : IEntityTypeConfiguration<AttendancePolicy>
{
    public void Configure(EntityTypeBuilder<AttendancePolicy> builder)
    {
        builder.ToTable("HrmAttendancePolicies");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.StandardWorkHours).HasPrecision(5, 2);
        builder.Property(x => x.HalfDayHours).HasPrecision(5, 2);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class ShiftScheduleConfiguration : IEntityTypeConfiguration<ShiftSchedule>
{
    public void Configure(EntityTypeBuilder<ShiftSchedule> builder)
    {
        builder.ToTable("HrmShiftSchedules");

        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.WorkingHours).HasPrecision(5, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.ShiftId });
        builder.HasIndex(x => new { x.TenantId, x.Title });

        builder.HasOne(x => x.Shift)
            .WithMany()
            .HasForeignKey(x => x.ShiftId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class EmployeeShiftAssignmentConfiguration : IEntityTypeConfiguration<EmployeeShiftAssignment>
{
    public void Configure(EntityTypeBuilder<EmployeeShiftAssignment> builder)
    {
        builder.ToTable("HrmEmployeeShiftAssignments");

        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });
        builder.HasIndex(x => new { x.TenantId, x.ShiftId });
        builder.HasIndex(x => new { x.TenantId, x.EffectiveFrom });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Shift)
            .WithMany()
            .HasForeignKey(x => x.ShiftId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ShiftSchedule)
            .WithMany()
            .HasForeignKey(x => x.ShiftScheduleId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class ShiftRotationConfiguration : IEntityTypeConfiguration<ShiftRotation>
{
    public void Configure(EntityTypeBuilder<ShiftRotation> builder)
    {
        builder.ToTable("HrmShiftRotations");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class ShiftRotationItemConfiguration : IEntityTypeConfiguration<ShiftRotationItem>
{
    public void Configure(EntityTypeBuilder<ShiftRotationItem> builder)
    {
        builder.ToTable("HrmShiftRotationItems");

        builder.HasIndex(x => new { x.TenantId, x.ShiftRotationId });

        builder.HasOne(x => x.ShiftRotation)
            .WithMany(r => r.Items)
            .HasForeignKey(x => x.ShiftRotationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Shift)
            .WithMany()
            .HasForeignKey(x => x.ShiftId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class WeeklyOffSetupConfiguration : IEntityTypeConfiguration<WeeklyOffSetup>
{
    public void Configure(EntityTypeBuilder<WeeklyOffSetup> builder)
    {
        builder.ToTable("HrmWeeklyOffSetups");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.DaysCsv).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class HolidayCalendarConfiguration : IEntityTypeConfiguration<HolidayCalendar>
{
    public void Configure(EntityTypeBuilder<HolidayCalendar> builder)
    {
        builder.ToTable("HrmHolidayCalendars");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.HolidayType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.HolidayDate });
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class OfficeTimeSetupConfiguration : IEntityTypeConfiguration<OfficeTimeSetup>
{
    public void Configure(EntityTypeBuilder<OfficeTimeSetup> builder)
    {
        builder.ToTable("HrmOfficeTimeSetups");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.StandardWorkHours).HasPrecision(5, 2);
        builder.Property(x => x.HalfDayHours).HasPrecision(5, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class OvertimePolicyConfiguration : IEntityTypeConfiguration<OvertimePolicy>
{
    public void Configure(EntityTypeBuilder<OvertimePolicy> builder)
    {
        builder.ToTable("HrmOvertimePolicies");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.OvertimeType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.RateMultiplier).HasPrecision(5, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class AttendanceDeviceSetupConfiguration : IEntityTypeConfiguration<AttendanceDeviceSetup>
{
    public void Configure(EntityTypeBuilder<AttendanceDeviceSetup> builder)
    {
        builder.ToTable("HrmAttendanceDevices");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.DeviceType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.SerialNumber).HasMaxLength(80).IsRequired();
        builder.Property(x => x.IpAddress).HasMaxLength(64);
        builder.Property(x => x.Location).HasMaxLength(160);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.SerialNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class AttendanceLocationSetupConfiguration : IEntityTypeConfiguration<AttendanceLocationSetup>
{
    public void Configure(EntityTypeBuilder<AttendanceLocationSetup> builder)
    {
        builder.ToTable("HrmAttendanceLocations");

        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.Latitude).HasPrecision(9, 6);
        builder.Property(x => x.Longitude).HasPrecision(9, 6);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("HrmAttendanceRecords");

        builder.Property(x => x.Status).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Source).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.Property(x => x.CorrectionReason).HasMaxLength(1000);
        builder.Property(x => x.ShiftName).HasMaxLength(160);
        builder.Property(x => x.ShiftCode).HasMaxLength(30);
        builder.Property(x => x.ShiftStartTime).HasColumnType("time");
        builder.Property(x => x.ShiftEndTime).HasColumnType("time");

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.AttendanceDate })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.AttendanceDate });
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.ShiftId });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });
        builder.HasIndex(x => new { x.TenantId, x.DepartmentId });
        builder.HasIndex(x => new { x.TenantId, x.SectionId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Shift)
            .WithMany()
            .HasForeignKey(x => x.ShiftId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.Department)
            .WithMany()
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.Section)
            .WithMany()
            .HasForeignKey(x => x.SectionId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class AttendancePunchConfiguration : IEntityTypeConfiguration<AttendancePunch>
{
    public void Configure(EntityTypeBuilder<AttendancePunch> builder)
    {
        builder.ToTable("HrmAttendancePunches");

        builder.Property(x => x.PunchType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Source).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.PunchTime });
        builder.HasIndex(x => new { x.TenantId, x.PunchTime });
        builder.HasIndex(x => new { x.TenantId, x.Source });
        builder.HasIndex(x => new { x.TenantId, x.BranchId });
        builder.HasIndex(x => new { x.TenantId, x.DepartmentId });
        builder.HasIndex(x => new { x.TenantId, x.SectionId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Device)
            .WithMany()
            .HasForeignKey(x => x.DeviceId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.Location)
            .WithMany()
            .HasForeignKey(x => x.LocationId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.Department)
            .WithMany()
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.Section)
            .WithMany()
            .HasForeignKey(x => x.SectionId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class AttendanceDeviceLogConfiguration : IEntityTypeConfiguration<AttendanceDeviceLog>
{
    public void Configure(EntityTypeBuilder<AttendanceDeviceLog> builder)
    {
        builder.ToTable("HrmAttendanceDeviceLogs");

        builder.Property(x => x.EmployeeNo).HasMaxLength(30);
        builder.Property(x => x.BiometricId).HasMaxLength(80);
        builder.Property(x => x.PunchType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.RawData).HasMaxLength(4000);
        builder.Property(x => x.ProcessStatus).HasMaxLength(30).IsRequired();
        builder.Property(x => x.ErrorMessage).HasMaxLength(1000);
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.PunchTime });
        builder.HasIndex(x => new { x.TenantId, x.ProcessStatus });
        builder.HasIndex(x => new { x.TenantId, x.DeviceId });

        builder.HasOne(x => x.Device)
            .WithMany()
            .HasForeignKey(x => x.DeviceId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class EmployeeBiometricMappingConfiguration : IEntityTypeConfiguration<EmployeeBiometricMapping>
{
    public void Configure(EntityTypeBuilder<EmployeeBiometricMapping> builder)
    {
        builder.ToTable("HrmEmployeeBiometricMappings");

        builder.Property(x => x.BiometricId).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.BiometricId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AttendanceDeviceConnectionConfiguration : IEntityTypeConfiguration<AttendanceDeviceConnection>
{
    public void Configure(EntityTypeBuilder<AttendanceDeviceConnection> builder)
    {
        builder.ToTable("HrmAttendanceDeviceConnections");

        builder.Property(x => x.ConnectionCodeHash).HasMaxLength(128).IsRequired();
        builder.Property(x => x.ConnectionCodePrefix).HasMaxLength(24).IsRequired();
        builder.Property(x => x.LastIpAddress).HasMaxLength(64);
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.DeviceId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.ConnectionCodeHash });

        builder.HasOne(x => x.Device)
            .WithMany()
            .HasForeignKey(x => x.DeviceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class AttendanceRegularizationConfiguration : IEntityTypeConfiguration<AttendanceRegularization>
{
    public void Configure(EntityTypeBuilder<AttendanceRegularization> builder)
    {
        builder.ToTable("HrmAttendanceRegularizations");

        builder.Property(x => x.RequestType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.RequestedStatus).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ApproverRemarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.AttendanceDate });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AttendanceImportBatchConfiguration : IEntityTypeConfiguration<AttendanceImportBatch>
{
    public void Configure(EntityTypeBuilder<AttendanceImportBatch> builder)
    {
        builder.ToTable("HrmAttendanceImportBatches");

        builder.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.FileType).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.ErrorSummary).HasMaxLength(4000);

        builder.HasIndex(x => new { x.TenantId, x.ImportedAt });
    }
}

public sealed class OvertimeRequestConfiguration : IEntityTypeConfiguration<OvertimeRequest>
{
    public void Configure(EntityTypeBuilder<OvertimeRequest> builder)
    {
        builder.ToTable("HrmOvertimeRequests");

        builder.Property(x => x.OvertimeType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ApproverRemarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.OvertimeDate });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class OvertimeEntryConfiguration : IEntityTypeConfiguration<OvertimeEntry>
{
    public void Configure(EntityTypeBuilder<OvertimeEntry> builder)
    {
        builder.ToTable("HrmOvertimeEntries");

        builder.Property(x => x.OvertimeType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Source).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.Property(x => x.RateMultiplier).HasPrecision(5, 2);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.OvertimeDate })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.OvertimeDate });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Policy)
            .WithMany()
            .HasForeignKey(x => x.PolicyId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class OvertimeAdjustmentConfiguration : IEntityTypeConfiguration<OvertimeAdjustment>
{
    public void Configure(EntityTypeBuilder<OvertimeAdjustment> builder)
    {
        builder.ToTable("HrmOvertimeAdjustments");

        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.OvertimeDate });
        builder.HasIndex(x => new { x.TenantId, x.OvertimeEntryId });

        builder.HasOne(x => x.OvertimeEntry)
            .WithMany()
            .HasForeignKey(x => x.OvertimeEntryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
