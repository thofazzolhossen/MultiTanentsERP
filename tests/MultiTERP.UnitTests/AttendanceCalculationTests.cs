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
        Assert.Equal(new TimeSpan(9, 0, 0), created.OfficeInTime);
        Assert.Equal(new TimeSpan(18, 0, 0), created.OfficeOutTime);
        Assert.Equal(0, created.GraceMinutes);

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
        harness.Db.ShiftSchedules.Add(new ShiftSchedule
        {
            TenantId = tenantId,
            ShiftId = shift.Id,
            Title = "Day Schedule",
            WorkingHours = 8m,
            BreakMinutes = 30,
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
        Assert.Equal(new TimeSpan(9, 0, 0), onTime.OfficeInTime);
        Assert.Equal(new TimeSpan(17, 0, 0), onTime.OfficeOutTime);
        Assert.Equal(10, onTime.GraceMinutes);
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
        var shift = new Shift
        {
            TenantId = tenantId,
            Name = "Day Shift",
            Code = "DAY",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(18, 0, 0),
            IsActive = true
        };
        harness.Db.Shifts.Add(shift);
        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-004", "Katherine", "Johnson");
        employee.ShiftId = shift.Id;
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
        Assert.Equal(shift.Id, record.ShiftId);
        Assert.Equal("Day Shift", record.ShiftName);
        Assert.Equal("DAY", record.ShiftCode);
        Assert.Equal(new TimeSpan(9, 0, 0), record.ShiftStartTime);
        Assert.Equal(new TimeSpan(18, 0, 0), record.ShiftEndTime);
    }

    [Fact]
    public async Task Manual_attendance_persists_effective_dated_shift_and_falls_back_to_employee_shift()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var dayShift = new Shift
        {
            TenantId = tenantId,
            Name = "Day Shift",
            Code = "DAY",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(17, 0, 0),
            IsActive = true
        };
        var nightShift = new Shift
        {
            TenantId = tenantId,
            Name = "Night Shift",
            Code = "NIGHT",
            StartTime = new TimeSpan(22, 0, 0),
            EndTime = new TimeSpan(6, 0, 0),
            IsActive = true
        };
        harness.Db.Shifts.AddRange(dayShift, nightShift);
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

        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-SHIFT", "Shift", "Worker");
        employee.ShiftId = dayShift.Id;
        var officeEmployee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-OFFICE", "Office", "Worker");
        harness.Db.EmployeeShiftAssignments.Add(new EmployeeShiftAssignment
        {
            TenantId = tenantId,
            EmployeeId = employee.Id,
            ShiftId = nightShift.Id,
            EffectiveFrom = Day,
            EffectiveTo = Day,
            IsActive = true
        });
        await harness.Db.SaveChangesAsync();

        var service = new AttendanceRecordService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));

        var nightRecord = await service.CreateAsync(new AttendanceRecordRequest
        {
            EmployeeId = employee.Id,
            AttendanceDate = Day,
            CheckInTime = Day.AddHours(22),
            CheckOutTime = Day.AddDays(1).AddHours(6),
            Status = AttendanceStatusValues.Present
        });

        Assert.Equal(nightShift.Id, nightRecord.ShiftId);
        Assert.Equal("Night Shift", nightRecord.ShiftName);
        Assert.Equal("NIGHT", nightRecord.ShiftCode);
        Assert.Equal(new TimeSpan(22, 0, 0), nightRecord.ShiftStartTime);
        Assert.Equal(new TimeSpan(6, 0, 0), nightRecord.ShiftEndTime);
        Assert.Equal(480, nightRecord.WorkMinutes);
        Assert.False(nightRecord.IsLate);
        Assert.False(nightRecord.IsEarlyOut);

        var nightPreview = await service.ResolveShiftAsync(employee.Id, Day);
        Assert.Equal(nightShift.Id, nightPreview.ShiftId);
        Assert.Equal("Night Shift", nightPreview.ShiftName);
        Assert.Equal("Shift", nightPreview.TimingSource);

        await service.UpdateAsync(nightRecord.Id, new AttendanceRecordRequest
        {
            EmployeeId = employee.Id,
            AttendanceDate = Day.AddDays(10),
            CheckInTime = Day.AddDays(10).AddHours(9),
            CheckOutTime = Day.AddDays(10).AddHours(17),
            Status = AttendanceStatusValues.Present
        });

        var dayRecord = await service.GetAsync(nightRecord.Id);
        Assert.NotNull(dayRecord);
        Assert.Equal(dayShift.Id, dayRecord!.ShiftId);
        Assert.Equal("Day Shift", dayRecord.ShiftName);
        Assert.Equal("DAY", dayRecord.ShiftCode);
        Assert.Equal(new TimeSpan(9, 0, 0), dayRecord.ShiftStartTime);
        Assert.Equal(new TimeSpan(17, 0, 0), dayRecord.ShiftEndTime);
        Assert.False(dayRecord.IsLate);
        Assert.False(dayRecord.IsEarlyOut);

        var officeRecord = await service.CreateAsync(new AttendanceRecordRequest
        {
            EmployeeId = officeEmployee.Id,
            AttendanceDate = Day,
            CheckInTime = Day.AddHours(9),
            CheckOutTime = Day.AddHours(18),
            Status = AttendanceStatusValues.Present
        });

        Assert.Null(officeRecord.ShiftId);
        Assert.Null(officeRecord.ShiftName);
        Assert.Null(officeRecord.ShiftCode);
        Assert.Null(officeRecord.ShiftStartTime);
        Assert.Null(officeRecord.ShiftEndTime);

        var officePreview = await service.ResolveShiftAsync(officeEmployee.Id, Day);
        Assert.Null(officePreview.ShiftId);
        Assert.Equal("OfficeTime", officePreview.TimingSource);
        Assert.Equal(Day.AddHours(9), officePreview.ShiftStart);
        Assert.Equal(Day.AddHours(18), officePreview.ShiftEnd);
    }

    [Fact]
    public async Task Bulk_punch_and_approval_paths_persist_resolved_shift_snapshot()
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
        var bulkEmployee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-BULK", "Bulk", "Worker");
        bulkEmployee.ShiftId = shift.Id;
        var punchEmployee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-PUNCH", "Punch", "Worker");
        punchEmployee.ShiftId = shift.Id;
        var approvalEmployee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-APR", "Approval", "Worker");
        approvalEmployee.ShiftId = shift.Id;
        harness.Db.AttendancePunches.AddRange(
            new AttendancePunch
            {
                TenantId = tenantId,
                EmployeeId = punchEmployee.Id,
                PunchTime = Day.AddHours(9),
                PunchType = "CheckIn",
                Source = AttendanceSourceValues.Manual
            },
            new AttendancePunch
            {
                TenantId = tenantId,
                EmployeeId = punchEmployee.Id,
                PunchTime = Day.AddHours(17),
                PunchType = "CheckOut",
                Source = AttendanceSourceValues.Manual
            });
        var regularization = new AttendanceRegularization
        {
            TenantId = tenantId,
            EmployeeId = approvalEmployee.Id,
            AttendanceDate = Day,
            RequestedCheckIn = Day.AddHours(9),
            RequestedCheckOut = Day.AddHours(17),
            RequestedStatus = AttendanceStatusValues.Present,
            Reason = "Missed punch",
            Status = "Pending"
        };
        harness.Db.AttendanceRegularizations.Add(regularization);
        await harness.Db.SaveChangesAsync();

        var currentUser = new AttendanceTestCurrentUser(userId, tenantId);
        var clock = new AttendanceFixedClock(Now);

        var bulkService = new BulkAttendanceService(harness.Db, currentUser, clock);
        await bulkService.ProcessAsync(new BulkAttendanceRequest
        {
            FromDate = Day,
            ToDate = Day,
            EmployeeId = bulkEmployee.Id,
            OverwriteExisting = true
        });

        var punchService = new PunchMachineAttendanceService(harness.Db, currentUser, clock);
        await punchService.ProcessAsync(new PunchMachineAttendanceRequest
        {
            FromDate = Day,
            ToDate = Day,
            EmployeeId = punchEmployee.Id,
            ProcessPendingLogs = false
        });

        var approvalService = new AttendanceApprovalService(harness.Db, currentUser, clock);
        await approvalService.ApproveAsync(regularization.Id, new AttendanceDecisionRequest());

        var records = harness.Db.AttendanceRecords.ToList();
        Assert.Equal(3, records.Count);
        foreach (var record in records)
        {
            Assert.Equal(shift.Id, record.ShiftId);
            Assert.Equal("Day Shift", record.ShiftName);
            Assert.Equal("DAY", record.ShiftCode);
            Assert.Equal(new TimeSpan(9, 0, 0), record.ShiftStartTime);
            Assert.Equal(new TimeSpan(17, 0, 0), record.ShiftEndTime);
        }

        Assert.Equal(
            AttendanceSourceValues.DeviceLog,
            records.Single(x => x.EmployeeId == punchEmployee.Id).Source);
        Assert.Equal(
            AttendanceSourceValues.Regularization,
            records.Single(x => x.EmployeeId == approvalEmployee.Id).Source);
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
    public async Task Attendance_policy_with_zero_grace_marks_late_and_early_out()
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
            Name = "Policy Without Grace",
            Code = "PWG",
            LateGraceMinutes = 0,
            EarlyLeavingGraceMinutes = 0,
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
    public async Task Attendance_policy_grace_drives_office_time_grace_for_late_and_early_out()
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
            Code = "GRACE",
            LateGraceMinutes = 20,
            EarlyLeavingGraceMinutes = 15,
            StandardWorkHours = 8m,
            HalfDayHours = 4m,
            IsDefault = true,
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
    public async Task Monitoring_default_date_uses_most_recently_entered_active_attendance()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-DATE", "Date", "Default");
        await harness.Db.SaveChangesAsync();

        var records = new AttendanceRecordService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));
        var monitoring = new AttendanceMonitoringService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));

        Assert.Equal(Now.Date, await monitoring.GetDefaultDateAsync());

        var dayRecord = await records.CreateAsync(new AttendanceRecordRequest
        {
            EmployeeId = employee.Id,
            AttendanceDate = Day,
            CheckInTime = Day.AddHours(9),
            CheckOutTime = Day.AddHours(18),
            Status = AttendanceStatusValues.Present
        });

        var laterDay = Day.AddDays(4);
        var laterRecord = await records.CreateAsync(new AttendanceRecordRequest
        {
            EmployeeId = employee.Id,
            AttendanceDate = laterDay,
            CheckInTime = laterDay.AddHours(12).AddMinutes(28),
            Status = AttendanceStatusValues.Present
        });

        var dayEntity = harness.Db.AttendanceRecords.Single(x => x.Id == dayRecord.Id);
        var laterEntity = harness.Db.AttendanceRecords.Single(x => x.Id == laterRecord.Id);
        laterEntity.CreationTime = Now.AddMinutes(-20);
        dayEntity.CreationTime = Now.AddMinutes(-10);
        await harness.Db.SaveChangesAsync();
        Assert.Equal(Day, await monitoring.GetDefaultDateAsync());

        dayEntity.IsDeleted = true;
        await harness.Db.SaveChangesAsync();
        Assert.Equal(laterDay, await monitoring.GetDefaultDateAsync());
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
    [Fact]
    public async Task Monitoring_supports_date_range_and_multi_select_org_filters()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var branchA = new Branch { TenantId = tenantId, Name = "Branch A", Code = "BA", IsActive = true };
        var branchB = new Branch { TenantId = tenantId, Name = "Branch B", Code = "BB", IsActive = true };
        var departmentA = new Department { TenantId = tenantId, Name = "Department A", Code = "DA", IsActive = true };
        var departmentB = new Department { TenantId = tenantId, Name = "Department B", Code = "DB", IsActive = true };
        harness.Db.Branches.AddRange(branchA, branchB);
        harness.Db.Departments.AddRange(departmentA, departmentB);
        await harness.Db.SaveChangesAsync();

        var sectionA = new Section
        {
            TenantId = tenantId,
            DepartmentId = departmentA.Id,
            Name = "Section A",
            Code = "SA",
            IsActive = true
        };
        var sectionB = new Section
        {
            TenantId = tenantId,
            DepartmentId = departmentB.Id,
            Name = "Section B",
            Code = "SB",
            IsActive = true
        };
        harness.Db.Sections.AddRange(sectionA, sectionB);
        await harness.Db.SaveChangesAsync();

        var employeeA = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-ORG-A", "Alpha", "Worker");
        var employeeB = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-ORG-B", "Beta", "Worker");
        var employeeC = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-ORG-C", "Gamma", "Worker");
        employeeA.BranchId = branchA.Id;
        employeeA.DepartmentId = departmentA.Id;
        employeeA.SectionId = sectionA.Id;
        employeeB.BranchId = branchA.Id;
        employeeB.DepartmentId = departmentB.Id;
        employeeB.SectionId = sectionB.Id;
        employeeC.BranchId = branchB.Id;
        employeeC.DepartmentId = departmentA.Id;
        employeeC.SectionId = sectionA.Id;

        harness.Db.AttendanceRecords.AddRange(
            new AttendanceRecord
            {
                TenantId = tenantId,
                EmployeeId = employeeA.Id,
                AttendanceDate = Day,
                CheckInTime = Day.AddHours(9).AddMinutes(40),
                CheckOutTime = Day.AddHours(18),
                Status = AttendanceStatusValues.Present,
                IsLate = true,
                WorkMinutes = 500,
                Source = AttendanceSourceValues.Manual
            },
            new AttendanceRecord
            {
                TenantId = tenantId,
                EmployeeId = employeeB.Id,
                AttendanceDate = Day,
                CheckInTime = Day.AddHours(9),
                CheckOutTime = Day.AddHours(18),
                Status = AttendanceStatusValues.Present,
                WorkMinutes = 540,
                Source = AttendanceSourceValues.Manual
            },
            new AttendanceRecord
            {
                TenantId = tenantId,
                EmployeeId = employeeC.Id,
                AttendanceDate = Day.AddDays(1),
                CheckInTime = Day.AddDays(1).AddHours(10),
                CheckOutTime = Day.AddDays(1).AddHours(18),
                Status = AttendanceStatusValues.Present,
                IsLate = true,
                WorkMinutes = 480,
                Source = AttendanceSourceValues.Manual
            });
        await harness.Db.SaveChangesAsync();

        var monitoring = new AttendanceMonitoringService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));

        var combinedFilter = new AttendanceMonitoringFilterRequest
        {
            FromDate = Day,
            ToDate = Day,
            BranchIds = [branchA.Id],
            DepartmentIds = [departmentB.Id],
            SectionIds = [sectionB.Id],
            EmployeeIds = [employeeB.Id]
        };
        var combinedRows = await monitoring.GetPresentAsync(combinedFilter);
        Assert.Single(combinedRows);
        Assert.Equal(employeeB.Id, combinedRows[0].EmployeeId);

        var branchRows = await monitoring.GetPresentAsync(new AttendanceMonitoringFilterRequest
        {
            FromDate = Day,
            ToDate = Day.AddDays(1),
            BranchIds = [branchA.Id]
        });
        Assert.Equal(2, branchRows.Count);
        Assert.Contains(branchRows, row => row.EmployeeId == employeeA.Id);
        Assert.Contains(branchRows, row => row.EmployeeId == employeeB.Id);

        var multiEmployeeRows = await monitoring.GetPresentAsync(new AttendanceMonitoringFilterRequest
        {
            FromDate = Day,
            ToDate = Day.AddDays(1),
            EmployeeIds = [employeeA.Id, employeeC.Id]
        });
        Assert.Equal(2, multiEmployeeRows.Count);
        Assert.DoesNotContain(multiEmployeeRows, row => row.EmployeeId == employeeB.Id);

        var lateRows = await monitoring.GetLateAsync(new AttendanceMonitoringFilterRequest
        {
            FromDate = Day,
            ToDate = Day.AddDays(1),
            BranchIds = [branchA.Id]
        });
        Assert.Single(lateRows);
        Assert.Equal(employeeA.Id, lateRows[0].EmployeeId);

        var dashboard = await monitoring.GetDashboardAsync(combinedFilter);
        Assert.Equal(1, dashboard.TotalEmployees);
        Assert.Equal(1, dashboard.Present);
        Assert.Equal(0, dashboard.Late);
        Assert.Equal(100m, dashboard.AttendanceRate);
        Assert.Single(dashboard.Departments);
        Assert.Equal("Department B", dashboard.Departments[0].DepartmentName);
        Assert.Equal(Day, dashboard.FromDate);
        Assert.Equal(Day, dashboard.ToDate);

        var history = await monitoring.GetHistoryAsync(
            new AttendanceMonitoringFilterRequest
            {
                FromDate = Day,
                ToDate = Day.AddDays(1),
                BranchIds = [branchA.Id],
                EmployeeIds = [employeeA.Id, employeeB.Id]
            },
            null);
        Assert.Equal(2, history.TotalRecords);
        Assert.Equal(2, history.PresentDays);
        Assert.Equal(1, history.LateDays);
        Assert.Null(history.EmployeeId);
        Assert.Null(history.EmployeeName);

        var lookups = await monitoring.GetLookupsAsync();
        Assert.Contains(lookups.Branches, option => option.Name == "Branch A");
        Assert.Contains(lookups.Departments, option => option.Name == "Department B");
        Assert.Contains(lookups.Sections, option => option.Name == "Section B");
        Assert.Contains(lookups.Employees, option => option.Id == employeeA.Id && option.BranchId == branchA.Id);
    }
}
