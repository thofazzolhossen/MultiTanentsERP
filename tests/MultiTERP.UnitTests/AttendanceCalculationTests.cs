using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using MultiTERP.Domain.HRM.Entities;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class AttendanceCalculationTests
{
    private static readonly DateTime Now = new(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Day = new(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Manual_entry_without_shift_uses_office_time_and_flags_late_and_early_out()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        harness.Db.OfficeTimeSetups.Add(new OfficeTimeSetup
        {
            TenantId = tenantId,
            Name = "Default Office Time",
            Code = "DEFAULT",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(18, 0, 0),
            BreakMinutes = 0,
            StandardWorkHours = 8m,
            HalfDayHours = 4m,
            IsDefault = true,
            IsActive = true
        });
        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-ADA", "Ada", "Lovelace");
        await harness.Db.SaveChangesAsync();

        var service = new AttendanceRecordService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));

        var created = await service.CreateAsync(new AttendanceRecordRequest
        {
            EmployeeId = employee.Id,
            AttendanceDate = Day,
            CheckInTime = Day.AddHours(14).AddMinutes(28),
            CheckOutTime = Day.AddHours(17).AddMinutes(32),
            Status = AttendanceStatusValues.Present,
            Source = AttendanceSourceValues.Manual
        });

        Assert.Equal(AttendanceStatusValues.Present, created.Status);
        Assert.Equal(184, created.WorkMinutes);
        Assert.True(created.IsLate);
        Assert.True(created.IsEarlyOut);
        Assert.Equal(AttendanceSourceValues.Manual, created.Source);

        var monitoring = new AttendanceMonitoringService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));

        var dashboard = await monitoring.GetDashboardAsync(Day);
        Assert.Equal(1, dashboard.Present);
        Assert.Equal(0, dashboard.Absent);
        Assert.Equal(0, dashboard.NotMarked);
        Assert.Equal(1, dashboard.Late);
        Assert.Equal(1, dashboard.EarlyOut);

        Assert.Single(await monitoring.GetLateAsync(Day, null));
        Assert.Single(await monitoring.GetEarlyOutAsync(Day, null));
        Assert.Single(await monitoring.GetPresentAsync(Day, null));
    }

    [Fact]
    public async Task Shift_schedule_policy_break_grace_and_overtime_drive_calculation()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var shift = new Shift
        {
            TenantId = tenantId,
            Name = "Day Shift",
            Code = "DAY",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(17, 0, 0),
            IsActive = true
        };
        harness.Db.Shifts.Add(shift);
        harness.Db.AttendancePolicies.Add(new AttendancePolicy
        {
            TenantId = tenantId,
            Name = "Default Policy",
            Code = "POL",
            LateGraceMinutes = 10,
            EarlyLeavingGraceMinutes = 5,
            StandardWorkHours = 8m,
            HalfDayHours = 4m,
            OvertimeEnabled = true,
            OvertimeAfterMinutes = 30,
            IsDefault = true,
            IsActive = true
        });
        harness.Db.OvertimePolicies.Add(new OvertimePolicy
        {
            TenantId = tenantId,
            Name = "Standard OT",
            Code = "OT",
            MinimumMinutes = 15,
            RoundingMinutes = 15,
            MaxMinutesPerDay = 120,
            IsDefault = true,
            IsActive = true
        });
        harness.Db.GraceTimeSetups.AddRange(
            new GraceTimeSetup
            {
                TenantId = tenantId,
                Name = "Late Grace",
                Code = "LATE",
                GraceType = "LateArrival",
                GraceMinutes = 10,
                EffectiveFrom = new DateTime(2026, 1, 1),
                IsActive = true
            },
            new GraceTimeSetup
            {
                TenantId = tenantId,
                Name = "Early Grace",
                Code = "EARLY",
                GraceType = "EarlyLeaving",
                GraceMinutes = 5,
                EffectiveFrom = new DateTime(2026, 1, 1),
                IsActive = true
            });
        harness.Db.ShiftSchedules.Add(new ShiftSchedule
        {
            TenantId = tenantId,
            ShiftId = shift.Id,
            Title = "Day Schedule",
            WorkingHours = 8m,
            BreakMinutes = 30,
            GraceMinutes = 10,
            OvertimeAfterMinutes = 30,
            EffectiveFrom = new DateTime(2026, 1, 1),
            IsActive = true
        });
        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-002", "Grace", "Hopper");
        employee.ShiftId = shift.Id;
        await harness.Db.SaveChangesAsync();

        var service = new AttendanceRecordService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));

        var onTime = await service.CreateAsync(new AttendanceRecordRequest
        {
            EmployeeId = employee.Id,
            AttendanceDate = Day,
            CheckInTime = Day.AddHours(9).AddMinutes(10),
            CheckOutTime = Day.AddHours(18).AddMinutes(30),
            Status = AttendanceStatusValues.Present,
            Source = AttendanceSourceValues.Biometric
        });

        Assert.False(onTime.IsLate);
        Assert.False(onTime.IsEarlyOut);
        // 09:10-18:30 = 560m, minus 30m break = 530m.
        Assert.Equal(530, onTime.WorkMinutes);
        // 530 - 480 standard - 30 overtime threshold = 20 -> rounded down to 15m.
        Assert.Equal(15, onTime.OvertimeMinutes);
        Assert.Equal(AttendanceSourceValues.Biometric, onTime.Source);

        await service.UpdateAsync(onTime.Id, new AttendanceRecordRequest
        {
            EmployeeId = employee.Id,
            AttendanceDate = Day,
            CheckInTime = Day.AddHours(9).AddMinutes(11),
            CheckOutTime = Day.AddHours(16).AddMinutes(54),
            Status = AttendanceStatusValues.HalfDay,
            Source = AttendanceSourceValues.Manual
        });

        var updated = await service.GetAsync(onTime.Id);
        Assert.NotNull(updated);
        Assert.Equal(AttendanceStatusValues.HalfDay, updated!.Status);
        Assert.True(updated.IsLate);
        Assert.True(updated.IsEarlyOut);
        // 09:11-16:54 = 463m, minus 30m break = 433m, below half-day 240? no, 433 >= 240.
        Assert.Equal(433, updated.WorkMinutes);
        Assert.Equal(0, updated.OvertimeMinutes);
    }

    [Fact]
    public async Task Correction_recalculates_flags_and_sets_correction_source()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");
        harness.Db.OfficeTimeSetups.Add(new OfficeTimeSetup
        {
            TenantId = tenantId,
            Name = "Default Office Time",
            Code = "DEFAULT",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(18, 0, 0),
            IsDefault = true,
            IsActive = true
        });
        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-003", "Alan", "Turing");
        await harness.Db.SaveChangesAsync();

        var service = new AttendanceRecordService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));
        var record = await service.CreateAsync(new AttendanceRecordRequest
        {
            EmployeeId = employee.Id,
            AttendanceDate = Day,
            CheckInTime = Day.AddHours(9),
            CheckOutTime = Day.AddHours(18),
            Status = AttendanceStatusValues.Present
        });
        Assert.False(record.IsLate);
        Assert.False(record.IsEarlyOut);

        var corrected = await service.CorrectAsync(record.Id, new AttendanceCorrectionRequest
        {
            CheckInTime = Day.AddHours(10),
            CheckOutTime = Day.AddHours(16),
            Status = AttendanceStatusValues.Present,
            CorrectionReason = "Missed punch"
        });

        Assert.True(corrected.IsCorrected);
        Assert.Equal(AttendanceSourceValues.Correction, corrected.Source);
        Assert.True(corrected.IsLate);
        Assert.True(corrected.IsEarlyOut);
    }

    [Fact]
    public async Task Import_sync_keeps_import_source_and_computes_flags()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");
        harness.Db.OfficeTimeSetups.Add(new OfficeTimeSetup
        {
            TenantId = tenantId,
            Name = "Default Office Time",
            Code = "DEFAULT",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(18, 0, 0),
            IsDefault = true,
            IsActive = true
        });
        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-004", "Katherine", "Johnson");
        await harness.Db.SaveChangesAsync();

        var catalog = await AttendanceTimingCatalog.LoadAsync(harness.Db, CancellationToken.None);
        var outcome = await AttendanceRecordSync.SyncManualAsync(
            harness.Db,
            tenantId,
            Guid.NewGuid(),
            Now,
            employee,
            Day,
            Day.AddHours(10),
            Day.AddHours(17),
            AttendanceStatusValues.Present,
            "Imported row",
            catalog,
            AttendanceSourceValues.Import,
            CancellationToken.None);
        await harness.Db.SaveChangesAsync();

        Assert.Equal(AttendanceSyncOutcome.Created, outcome);
        var record = harness.Db.AttendanceRecords.Single(x => x.EmployeeId == employee.Id);
        Assert.Equal(AttendanceSourceValues.Import, record.Source);
        Assert.True(record.IsLate);
        Assert.True(record.IsEarlyOut);
        Assert.Equal(420, record.WorkMinutes);
    }

    [Fact]
    public async Task Monitoring_counts_lists_status_breakdown_and_history_filter_stay_consistent()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");
        harness.Db.OfficeTimeSetups.Add(new OfficeTimeSetup
        {
            TenantId = tenantId,
            Name = "Default Office Time",
            Code = "DEFAULT",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(18, 0, 0),
            IsDefault = true,
            IsActive = true
        });
        var lateEmployee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-A", "Late", "Starter");
        var absentEmployee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-B", "Marked", "Absent");
        var unmarkedEmployee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-C", "Not", "Marked");
        await harness.Db.SaveChangesAsync();

        var records = new AttendanceRecordService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));
        await records.CreateAsync(new AttendanceRecordRequest
        {
            EmployeeId = lateEmployee.Id,
            AttendanceDate = Day,
            CheckInTime = Day.AddHours(14).AddMinutes(28),
            CheckOutTime = Day.AddHours(17).AddMinutes(32),
            Status = AttendanceStatusValues.Present
        });
        await records.CreateAsync(new AttendanceRecordRequest
        {
            EmployeeId = absentEmployee.Id,
            AttendanceDate = Day,
            Status = AttendanceStatusValues.Absent
        });

        var monitoring = new AttendanceMonitoringService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));

        var dashboard = await monitoring.GetDashboardAsync(Day);
        Assert.Equal(3, dashboard.TotalEmployees);
        Assert.Equal(1, dashboard.Present);
        Assert.Equal(1, dashboard.Absent);
        Assert.Equal(1, dashboard.NotMarked);
        Assert.Equal(1, dashboard.Late);
        Assert.Equal(1, dashboard.EarlyOut);
        Assert.Equal(33.3m, dashboard.AttendanceRate);
        Assert.Equal(1, dashboard.StatusBreakdown.Single(x => x.Status == "Present").Count);
        Assert.Equal(1, dashboard.StatusBreakdown.Single(x => x.Status == "Absent").Count);
        Assert.Equal(1, dashboard.StatusBreakdown.Single(x => x.Status == "NotMarked").Count);

        // Absent list includes explicit absent plus unmarked employees.
        var absentList = await monitoring.GetAbsentAsync(Day, null);
        Assert.Equal(2, absentList.Count);
        Assert.Contains(absentList, x => x.EmployeeId == absentEmployee.Id && x.Status == "Absent");
        Assert.Contains(absentList, x => x.EmployeeId == unmarkedEmployee.Id && x.Status == "Absent");
        Assert.Single(await monitoring.GetPresentAsync(Day, null));
        Assert.Single(await monitoring.GetLateAsync(Day, null));
        Assert.Single(await monitoring.GetEarlyOutAsync(Day, null));

        var history = await monitoring.GetHistoryAsync(lateEmployee.Id, Day, Day, "Late");
        Assert.Single(history.Records);
        Assert.Equal(1, history.LateDays);
        Assert.Equal(1, history.PresentDays);
        Assert.Equal(0, history.MissingPunchDays);
    }

    [Fact]
    public async Task Empty_grace_time_setup_means_zero_grace_even_when_policy_has_grace()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        harness.Db.OfficeTimeSetups.Add(new OfficeTimeSetup
        {
            TenantId = tenantId,
            Name = "Default Office Time",
            Code = "DEFAULT",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(18, 0, 0),
            StandardWorkHours = 8m,
            HalfDayHours = 4m,
            IsDefault = true,
            IsActive = true
        });
        harness.Db.AttendancePolicies.Add(new AttendancePolicy
        {
            TenantId = tenantId,
            Name = "Policy With Grace",
            Code = "PWG",
            LateGraceMinutes = 15,
            EarlyLeavingGraceMinutes = 15,
            StandardWorkHours = 8m,
            HalfDayHours = 4m,
            IsDefault = true,
            IsActive = true
        });
        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-NOG", "No", "Grace");
        await harness.Db.SaveChangesAsync();

        var service = new AttendanceRecordService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));

        var record = await service.CreateAsync(new AttendanceRecordRequest
        {
            EmployeeId = employee.Id,
            AttendanceDate = Day,
            CheckInTime = Day.AddHours(9).AddMinutes(1),
            CheckOutTime = Day.AddHours(17).AddMinutes(59),
            Status = AttendanceStatusValues.Present
        });

        Assert.True(record.IsLate);
        Assert.True(record.IsEarlyOut);
    }

    [Fact]
    public async Task Grace_time_setup_drives_office_time_grace_for_late_and_early_out()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        harness.Db.OfficeTimeSetups.Add(new OfficeTimeSetup
        {
            TenantId = tenantId,
            Name = "Default Office Time",
            Code = "DEFAULT",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(18, 0, 0),
            BreakMinutes = 0,
            StandardWorkHours = 8m,
            HalfDayHours = 4m,
            IsDefault = true,
            IsActive = true
        });
        harness.Db.GraceTimeSetups.AddRange(
            new GraceTimeSetup
            {
                TenantId = tenantId,
                Name = "Late Grace",
                Code = "LATE",
                GraceType = "LateArrival",
                GraceMinutes = 20,
                EffectiveFrom = new DateTime(2026, 1, 1),
                IsActive = true
            },
            new GraceTimeSetup
            {
                TenantId = tenantId,
                Name = "Early Grace",
                Code = "EARLY",
                GraceType = "EarlyLeaving",
                GraceMinutes = 15,
                EffectiveFrom = new DateTime(2026, 1, 1),
                IsActive = true
            });
        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-GRACE", "Grace", "Period");
        await harness.Db.SaveChangesAsync();

        var service = new AttendanceRecordService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));

        var withinGrace = await service.CreateAsync(new AttendanceRecordRequest
        {
            EmployeeId = employee.Id,
            AttendanceDate = Day,
            CheckInTime = Day.AddHours(9).AddMinutes(15),
            CheckOutTime = Day.AddHours(17).AddMinutes(50),
            Status = AttendanceStatusValues.Present
        });
        Assert.False(withinGrace.IsLate);
        Assert.False(withinGrace.IsEarlyOut);

        var outsideGrace = await service.CreateAsync(new AttendanceRecordRequest
        {
            EmployeeId = employee.Id,
            AttendanceDate = Day.AddDays(1),
            CheckInTime = Day.AddDays(1).AddHours(9).AddMinutes(21),
            CheckOutTime = Day.AddDays(1).AddHours(17).AddMinutes(44),
            Status = AttendanceStatusValues.Present
        });
        Assert.True(outsideGrace.IsLate);
        Assert.True(outsideGrace.IsEarlyOut);
    }

    [Fact]
    public async Task Office_time_setup_crud_enforces_unique_code_and_single_default()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new OfficeTimeSetupService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));

        var first = await service.CreateAsync(new OfficeTimeSetupRequest
        {
            Name = " Head Office ",
            Code = " ho ",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(18, 0, 0),
            BreakMinutes = 30,
            StandardWorkHours = 8,
            HalfDayHours = 4,
            OvertimeEnabled = true,
            OvertimeAfterMinutes = 30,
            IsDefault = true,
            IsActive = true
        });
        Assert.Equal("Head Office", first.Name);
        Assert.Equal("HO", first.Code);
        Assert.True(first.IsDefault);

        var duplicate = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(new OfficeTimeSetupRequest
            {
                Name = "Duplicate",
                Code = "ho",
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(18, 0, 0),
                StandardWorkHours = 8,
                HalfDayHours = 4,
                IsActive = true
            }));
        Assert.Contains("already exists", string.Join(" ", duplicate.Errors));

        var second = await service.CreateAsync(new OfficeTimeSetupRequest
        {
            Name = "Branch Office",
            Code = "BR",
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(19, 0, 0),
            StandardWorkHours = 8,
            HalfDayHours = 4,
            IsDefault = true,
            IsActive = true
        });

        var list = await service.GetAllAsync();
        Assert.Equal(2, list.Count);
        Assert.False(list.Single(x => x.Id == first.Id).IsDefault);
        Assert.True(list.Single(x => x.Id == second.Id).IsDefault);

        await service.DeleteAsync(first.Id);
        Assert.Null(await service.GetAsync(first.Id));
    }

    [Fact]
    public async Task Monitoring_timing_summary_uses_resolved_office_and_grace_setup_timing()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        harness.Db.OfficeTimeSetups.Add(new OfficeTimeSetup
        {
            TenantId = tenantId,
            Name = "Default Office Time",
            Code = "DEFAULT",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(18, 0, 0),
            BreakMinutes = 0,
            StandardWorkHours = 8m,
            HalfDayHours = 4m,
            IsDefault = true,
            IsActive = true
        });
        harness.Db.AttendancePolicies.Add(new AttendancePolicy
        {
            TenantId = tenantId,
            Name = "Policy With Grace",
            Code = "PWG",
            LateGraceMinutes = 15,
            EarlyLeavingGraceMinutes = 15,
            StandardWorkHours = 8m,
            HalfDayHours = 4m,
            IsDefault = true,
            IsActive = true
        });
        var shift = new Shift
        {
            TenantId = tenantId,
            Name = "Late Shift",
            Code = "LATE",
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(19, 0, 0),
            IsActive = true
        };
        harness.Db.Shifts.Add(shift);
        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-TIME", "Time", "Keeper");
        employee.ShiftId = shift.Id;
        await harness.Db.SaveChangesAsync();

        var monitoring = new AttendanceMonitoringService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));

        var officeTiming = await monitoring.GetTimingAsync(Day, null);
        Assert.Equal(Day.AddHours(9), officeTiming.OfficeInTime);
        Assert.Equal(Day.AddHours(18), officeTiming.OfficeOutTime);
        Assert.Equal(0, officeTiming.GraceMinutes);
        Assert.Equal(Day.AddHours(9), officeTiming.OfficeInTimeWithGrace);
        Assert.Equal(0, officeTiming.EarlyGraceMinutes);
        Assert.Equal("OfficeTime", officeTiming.TimingSource);

        harness.Db.GraceTimeSetups.AddRange(
            new GraceTimeSetup
            {
                TenantId = tenantId,
                Name = "Late Grace",
                Code = "LATE",
                GraceType = "LateArrival",
                GraceMinutes = 12,
                EffectiveFrom = new DateTime(2026, 1, 1),
                IsActive = true
            },
            new GraceTimeSetup
            {
                TenantId = tenantId,
                Name = "Early Grace",
                Code = "EARLY",
                GraceType = "EarlyLeaving",
                GraceMinutes = 8,
                EffectiveFrom = new DateTime(2026, 1, 1),
                IsActive = true
            });
        await harness.Db.SaveChangesAsync();

        var employeeTiming = await monitoring.GetTimingAsync(Day, employee.Id);
        Assert.Equal(Day.AddHours(10), employeeTiming.OfficeInTime);
        Assert.Equal(Day.AddHours(19), employeeTiming.OfficeOutTime);
        Assert.Equal(12, employeeTiming.GraceMinutes);
        Assert.Equal(Day.AddHours(10).AddMinutes(12), employeeTiming.OfficeInTimeWithGrace);
        Assert.Equal(8, employeeTiming.EarlyGraceMinutes);
        Assert.Equal(Day.AddHours(19).AddMinutes(-8), employeeTiming.OfficeOutTimeWithGrace);
        Assert.Equal("Shift", employeeTiming.TimingSource);
    }

    [Fact]
    public void Overtime_policy_minimum_rounding_and_max_are_applied()
    {
        var timing = new AttendanceTimingRule(
            null,
            null,
            0,
            0,
            0,
            8m,
            4m,
            OvertimeEnabled: true,
            OvertimeAfterMinutes: 30,
            OvertimeMinimumMinutes: 15,
            OvertimeRoundingMinutes: 15,
            OvertimeMaxMinutes: 60,
            "Test");

        // 8h + 30m threshold = 510m before OT starts.
        Assert.Equal(0, AttendanceCalculationEngine.CalculateOvertimeMinutes(520, timing));
        Assert.Equal(15, AttendanceCalculationEngine.CalculateOvertimeMinutes(530, timing));
        Assert.Equal(60, AttendanceCalculationEngine.CalculateOvertimeMinutes(900, timing));
        Assert.Equal(0, AttendanceCalculationEngine.CalculateOvertimeMinutes(
            900,
            timing with { OvertimeEnabled = false }));
    }
}
