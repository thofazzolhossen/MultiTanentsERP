using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using MultiTERP.Domain.HRM.Entities;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class AttendanceDeviceCodeTests
{
    [Fact]
    public void Creates_prefixed_opaque_codes_hashes_and_matches_safely()
    {
        var first = AttendanceDeviceCode.Create();
        var second = AttendanceDeviceCode.Create();

        Assert.StartsWith("dev_", first);
        Assert.NotEqual(first, second);
        Assert.Equal(12, AttendanceDeviceCode.ShortPrefix(first).Length);
        Assert.Equal("short", AttendanceDeviceCode.ShortPrefix("short"));

        var hash = AttendanceDeviceCode.Hash(first);
        Assert.NotEqual(first, hash);
        Assert.True(AttendanceDeviceCode.Matches(first, hash));
        Assert.True(AttendanceDeviceCode.Matches("  " + first + " ", hash));
        Assert.False(AttendanceDeviceCode.Matches(second, hash));
        Assert.False(AttendanceDeviceCode.Matches(first, "not-valid-base64"));
        Assert.False(AttendanceDeviceCode.Matches(string.Empty, hash));
        Assert.False(AttendanceDeviceCode.Matches(first, string.Empty));
        Assert.False(AttendanceDeviceCode.Matches(null, hash));
    }
}

public sealed class EmployeeBiometricMappingServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 26, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Mappings_support_crud_search_normalization_and_duplicate_validation()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var alice = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-001", "Alice", "One");
        var bob = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-002", "Bob", "Two");
        await harness.Db.SaveChangesAsync();

        var service = new EmployeeBiometricMappingService(
            harness.Db,
            new AttendanceTestCurrentUser(userId, tenantId),
            new AttendanceFixedClock(Now));

        var created = await service.CreateAsync(new EmployeeBiometricMappingRequest
        {
            EmployeeId = alice.Id,
            BiometricId = " 1001 ",
            Remarks = "  Enrolled at gate  "
        });

        Assert.Equal("1001", created.BiometricId);
        Assert.Equal("Enrolled at gate", created.Remarks);
        Assert.Equal(alice.Id, created.EmployeeId);
        Assert.Equal("EMP-001", created.EmployeeNo);
        Assert.Equal("Alice One", created.EmployeeName);
        Assert.Equal(Now, created.CreationTime);
        Assert.Null(created.LastModificationTime);

        var second = await service.CreateAsync(new EmployeeBiometricMappingRequest
        {
            EmployeeId = bob.Id,
            BiometricId = "Badge-2002",
            Remarks = "   "
        });
        Assert.Null(second.Remarks);

        var duplicate = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(new EmployeeBiometricMappingRequest
            {
                EmployeeId = bob.Id,
                BiometricId = "badge-2002"
            }));
        Assert.Contains("already mapped", string.Join(" ", duplicate.Errors));

        var unknownEmployee = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(new EmployeeBiometricMappingRequest
            {
                EmployeeId = Guid.NewGuid(),
                BiometricId = "9999"
            }));
        Assert.Contains("no longer exists", string.Join(" ", unknownEmployee.Errors));

        var all = await service.GetAllAsync(null);
        Assert.Equal(2, all.Count);
        Assert.Equal("EMP-001", all[0].EmployeeNo);
        Assert.Equal("EMP-002", all[1].EmployeeNo);
        Assert.Single(await service.GetAllAsync("2002"));
        Assert.Single(await service.GetAllAsync("alice"));
        Assert.Single(await service.GetAllAsync("emp-002"));

        var lookups = await service.GetLookupsAsync();
        Assert.Contains(lookups.Employees, x => x.Id == alice.Id);
        Assert.Contains(lookups.Employees, x => x.Id == bob.Id);

        var later = Now.AddHours(1);
        var updatingService = new EmployeeBiometricMappingService(
            harness.Db,
            new AttendanceTestCurrentUser(Guid.NewGuid(), tenantId),
            new AttendanceFixedClock(later));

        await updatingService.UpdateAsync(created.Id, new EmployeeBiometricMappingRequest
        {
            EmployeeId = bob.Id,
            BiometricId = " 3003 ",
            Remarks = "   "
        });

        var updated = await service.GetAsync(created.Id);
        Assert.NotNull(updated);
        Assert.Equal(bob.Id, updated!.EmployeeId);
        Assert.Equal("3003", updated.BiometricId);
        Assert.Equal("EMP-002", updated.EmployeeNo);
        Assert.Null(updated.Remarks);
        Assert.Equal(later, updated.LastModificationTime);

        var conflictingUpdate = await Assert.ThrowsAsync<ValidationAppException>(() =>
            updatingService.UpdateAsync(second.Id, new EmployeeBiometricMappingRequest
            {
                EmployeeId = alice.Id,
                BiometricId = "3003"
            }));
        Assert.Contains("already mapped", string.Join(" ", conflictingUpdate.Errors));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            updatingService.UpdateAsync(Guid.NewGuid(), new EmployeeBiometricMappingRequest
            {
                EmployeeId = alice.Id,
                BiometricId = "4004"
            }));

        await service.DeleteAsync(second.Id);
        Assert.Null(await service.GetAsync(second.Id));
        Assert.Single(await service.GetAllAsync(null));
        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(second.Id));
    }

    [Fact]
    public async Task Mappings_and_duplicate_checks_are_tenant_isolated()
    {
        await using var harness = new TestHarness();
        var acmeId = Guid.NewGuid();
        var globexId = Guid.NewGuid();
        harness.AddTenant(acmeId, "acme");
        harness.AddTenant(globexId, "globex");

        var acmeEmployee = AttendanceMachineTestData.AddEmployee(harness, acmeId, "EMP-A", "Acme", "One");
        var globexEmployee = AttendanceMachineTestData.AddEmployee(harness, globexId, "EMP-G", "Globex", "One");
        await harness.Db.SaveChangesAsync();

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeService = new EmployeeBiometricMappingService(
            harness.Db,
            new AttendanceTestCurrentUser(Guid.NewGuid(), acmeId),
            new AttendanceFixedClock(Now));
        var acmeMapping = await acmeService.CreateAsync(new EmployeeBiometricMappingRequest
        {
            EmployeeId = acmeEmployee.Id,
            BiometricId = "SHARED-ID"
        });

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexService = new EmployeeBiometricMappingService(
            harness.Db,
            new AttendanceTestCurrentUser(Guid.NewGuid(), globexId),
            new AttendanceFixedClock(Now));

        Assert.Empty(await globexService.GetAllAsync(null));
        Assert.Null(await globexService.GetAsync(acmeMapping.Id));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            globexService.UpdateAsync(acmeMapping.Id, new EmployeeBiometricMappingRequest
            {
                EmployeeId = globexEmployee.Id,
                BiometricId = "CHANGED"
            }));
        await Assert.ThrowsAsync<NotFoundException>(() => globexService.DeleteAsync(acmeMapping.Id));

        // The same biometric ID can be mapped independently in another tenant.
        var globexMapping = await globexService.CreateAsync(new EmployeeBiometricMappingRequest
        {
            EmployeeId = globexEmployee.Id,
            BiometricId = "SHARED-ID"
        });
        Assert.Equal("EMP-G", globexMapping.EmployeeNo);

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeRows = await acmeService.GetAllAsync(null);
        Assert.Single(acmeRows);
        Assert.Equal("EMP-A", acmeRows[0].EmployeeNo);
    }
}

public sealed class AttendanceDeviceIngressServiceTests
{
    private static readonly DateTime Now = new(2032, 6, 1, 16, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Ingests_matches_dedupes_heartbeats_and_rejects_bad_codes()
    {
        await using var harness = new TestHarness();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        harness.AddTenant(tenantA, "acme");
        harness.AddTenant(tenantB, "globex");

        var employeeOne = AttendanceMachineTestData.AddEmployee(harness, tenantA, "EMP-001", "Alice", "One");
        AttendanceMachineTestData.AddEmployee(harness, tenantA, "EMP-002", "Bob", "Two");
        AttendanceMachineTestData.AddMapping(harness, tenantA, employeeOne.Id, "BIO-1");

        var deviceA = AttendanceMachineTestData.AddDevice(
            harness, tenantA, "Gate A", "DEV-A");
        var deviceB = AttendanceMachineTestData.AddDevice(
            harness, tenantB, "Globex Gate", "DEV-B");

        const string codeA = "dev_acme_connection_code";
        const string codeB = "dev_globex_connection_code";
        var connectionA = AttendanceMachineTestData.AddConnection(harness, tenantA, deviceA.Id, codeA);
        var connectionB = AttendanceMachineTestData.AddConnection(harness, tenantB, deviceB.Id, codeB);
        await harness.Db.SaveChangesAsync();

        var clock = new AttendanceMutableClock(Now);
        var ingress = new AttendanceDeviceIngressService(harness.Db, clock);

        var missing = await ingress.IngestPunchAsync(null, new AttendanceDevicePunchInput
        {
            BiometricId = "BIO-1",
            PunchTime = Now
        }, "10.0.0.1");
        Assert.Equal(AttendanceDeviceIngestStatus.Unauthorized, missing.Status);
        Assert.False(missing.Success);
        Assert.Contains("X-Device-Code", missing.Message);

        var invalidCode = await ingress.HeartbeatAsync("dev_not_real", "10.0.0.1");
        Assert.Equal(AttendanceDeviceIngestStatus.Unauthorized, invalidCode.Status);
        Assert.False(invalidCode.Success);

        var firstPunchTime = new DateTime(2032, 6, 1, 9, 0, 0, DateTimeKind.Utc);
        var first = await ingress.IngestPunchAsync(codeA, new AttendanceDevicePunchInput
        {
            BiometricId = " BIO-1 ",
            EmployeeNo = "EMP-002",
            PunchTime = firstPunchTime,
            PunchType = "checkin",
            RawData = "  raw payload  ",
            Remarks = "  gate reader  "
        }, "10.0.0.5");

        Assert.Equal(AttendanceDeviceIngestStatus.Accepted, first.Status);
        Assert.True(first.Success);
        Assert.Equal(deviceA.Id, first.DeviceId);
        Assert.Equal("Gate A", first.DeviceName);
        Assert.Equal(1, first.Received);
        Assert.Equal(1, first.Accepted);
        Assert.Equal(1, first.Matched);
        Assert.Equal(0, first.Unmatched);
        Assert.Equal(0, first.Duplicates);
        Assert.Equal(0, first.Invalid);

        var firstLog = await harness.Db.AttendanceDeviceLogs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(x => x.TenantId == tenantA);
        Assert.Equal(employeeOne.Id, firstLog.EmployeeId);
        Assert.Equal("EMP-001", firstLog.EmployeeNo);
        Assert.Equal("BIO-1", firstLog.BiometricId);
        Assert.Equal("CheckIn", firstLog.PunchType);
        Assert.Equal("raw payload", firstLog.RawData);
        Assert.Equal("gate reader", firstLog.Remarks);
        Assert.Equal("Pending", firstLog.ProcessStatus);
        Assert.False(firstLog.IsProcessed);
        Assert.Equal(deviceA.Id, firstLog.DeviceId);
        Assert.Equal(Now, firstLog.CreationTime);

        var storedConnection = await harness.Db.AttendanceDeviceConnections
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(x => x.Id == connectionA.Id);
        Assert.Equal(Now, storedConnection.LastSeenAtUtc);
        Assert.Equal(firstPunchTime, storedConnection.LastPunchAtUtc);
        Assert.Equal("10.0.0.5", storedConnection.LastIpAddress);

        var duplicate = await ingress.IngestPunchAsync(codeA, new AttendanceDevicePunchInput
        {
            BiometricId = "BIO-1",
            EmployeeNo = "EMP-002",
            PunchTime = firstPunchTime,
            PunchType = "CheckIn"
        }, "10.0.0.6");
        Assert.Equal(AttendanceDeviceIngestStatus.Accepted, duplicate.Status);
        Assert.Equal(1, duplicate.Received);
        Assert.Equal(0, duplicate.Accepted);
        Assert.Equal(1, duplicate.Duplicates);
        Assert.Equal(0, duplicate.Matched);
        Assert.Equal(0, duplicate.Unmatched);
        Assert.Equal(1, await harness.Db.AttendanceDeviceLogs.IgnoreQueryFilters()
            .CountAsync(x => x.TenantId == tenantA));

        var noon = new DateTime(2032, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        var later = new DateTime(2032, 6, 1, 12, 10, 0, DateTimeKind.Utc);
        var batch = await ingress.IngestPunchesAsync(codeA, new AttendanceDevicePunchBatchRequest
        {
            Punches =
            [
                new AttendanceDevicePunchInput
                {
                    UserId = "BIO-1",
                    PunchTime = noon,
                    PunchType = "CheckOut"
                },
                new AttendanceDevicePunchInput
                {
                    UserId = "BIO-1",
                    PunchTime = noon,
                    PunchType = "CheckOut"
                },
                new AttendanceDevicePunchInput
                {
                    EmployeeNo = "EMP-002",
                    PunchTime = noon,
                    PunchType = "CheckIn"
                },
                new AttendanceDevicePunchInput
                {
                    BiometricId = "BIO-UNKNOWN",
                    PunchTime = noon,
                    PunchType = "CheckIn"
                },
                new AttendanceDevicePunchInput
                {
                    EmployeeNo = "EMP-002",
                    PunchTime = default,
                    PunchType = "CheckIn"
                },
                new AttendanceDevicePunchInput
                {
                    PunchTime = noon,
                    PunchType = "CheckIn"
                },
                new AttendanceDevicePunchInput
                {
                    BiometricId = "BIO-1",
                    PunchTime = noon,
                    PunchType = "Lunch"
                },
                new AttendanceDevicePunchInput
                {
                    EmployeeNo = "EMP-001",
                    PunchTime = later,
                    PunchType = "CheckOut"
                }
            ]
        }, "10.0.0.7");

        Assert.Equal(AttendanceDeviceIngestStatus.Accepted, batch.Status);
        Assert.Equal(8, batch.Received);
        Assert.Equal(4, batch.Accepted);
        Assert.Equal(1, batch.Duplicates);
        Assert.Equal(3, batch.Invalid);
        Assert.Equal(3, batch.Matched);
        Assert.Equal(1, batch.Unmatched);
        Assert.Equal(3, batch.Errors.Count);
        Assert.Contains(batch.Errors, x => x.StartsWith("Punch 5:", StringComparison.Ordinal));
        Assert.Contains(batch.Errors, x => x.StartsWith("Punch 6:", StringComparison.Ordinal));
        Assert.Contains(batch.Errors, x => x.StartsWith("Punch 7:", StringComparison.Ordinal));

        var tenantALogs = await harness.Db.AttendanceDeviceLogs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantA)
            .OrderBy(x => x.PunchTime)
            .ToListAsync();
        Assert.Equal(5, tenantALogs.Count);
        Assert.Contains(tenantALogs, x => x.PunchTime == noon &&
                                         x.BiometricId == "BIO-1" &&
                                         x.EmployeeId == employeeOne.Id &&
                                         x.PunchType == "CheckOut");
        Assert.Contains(tenantALogs, x => x.PunchTime == noon &&
                                         x.EmployeeNo == "EMP-002" &&
                                         x.EmployeeId != employeeOne.Id &&
                                         x.BiometricId is null);
        Assert.Contains(tenantALogs, x => x.BiometricId == "BIO-UNKNOWN" &&
                                         x.EmployeeId is null);
        Assert.Contains(tenantALogs, x => x.PunchTime == later &&
                                         x.EmployeeNo == "EMP-001" &&
                                         x.EmployeeId == employeeOne.Id);

        // Heartbeat refreshes the connection state without needing a punch.
        clock.UtcNow = Now.AddMinutes(2);
        var heartbeat = await ingress.HeartbeatAsync(codeA, "10.0.0.9");
        Assert.Equal(AttendanceDeviceIngestStatus.Accepted, heartbeat.Status);
        Assert.True(heartbeat.Success);
        Assert.Equal(deviceA.Id, heartbeat.DeviceId);
        Assert.Equal(clock.UtcNow, heartbeat.LastSeenAtUtc);

        var afterHeartbeat = await harness.Db.AttendanceDeviceConnections
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(x => x.Id == connectionA.Id);
        Assert.Equal(clock.UtcNow, afterHeartbeat.LastSeenAtUtc);
        Assert.Equal("10.0.0.9", afterHeartbeat.LastIpAddress);

        // Revoked codes and inactive devices are rejected.
        connectionA.IsEnabled = false;
        await harness.Db.SaveChangesAsync();
        var disabledPunch = await ingress.IngestPunchAsync(codeA, new AttendanceDevicePunchInput
        {
            BiometricId = "BIO-1",
            PunchTime = noon.AddMinutes(15),
            PunchType = "CheckIn"
        }, "10.0.0.10");
        Assert.Equal(AttendanceDeviceIngestStatus.Disabled, disabledPunch.Status);
        Assert.False(disabledPunch.Success);
        Assert.Contains("revoked", disabledPunch.Message);
        Assert.Equal(AttendanceDeviceIngestStatus.Disabled,
            (await ingress.HeartbeatAsync(codeA, "10.0.0.10")).Status);

        connectionA.IsEnabled = true;
        deviceA.IsActive = false;
        await harness.Db.SaveChangesAsync();
        var inactiveDevice = await ingress.HeartbeatAsync(codeA, "10.0.0.10");
        Assert.Equal(AttendanceDeviceIngestStatus.Disabled, inactiveDevice.Status);
        Assert.Contains("inactive", inactiveDevice.Message, StringComparison.OrdinalIgnoreCase);

        // A connection code resolves only its own tenant: tenant B matches neither
        // tenant A's mapping nor tenant A's employee number.
        var tenantBStart = new DateTime(2032, 6, 2, 9, 0, 0, DateTimeKind.Utc);
        var tenantBBatch = await ingress.IngestPunchesAsync(codeB, new AttendanceDevicePunchBatchRequest
        {
            Punches =
            [
                new AttendanceDevicePunchInput
                {
                    BiometricId = "BIO-1",
                    PunchTime = tenantBStart,
                    PunchType = "CheckIn"
                },
                new AttendanceDevicePunchInput
                {
                    EmployeeNo = "EMP-001",
                    PunchTime = tenantBStart.AddMinutes(1),
                    PunchType = "CheckIn"
                }
            ]
        }, "10.1.0.5");

        Assert.Equal(AttendanceDeviceIngestStatus.Accepted, tenantBBatch.Status);
        Assert.Equal(2, tenantBBatch.Accepted);
        Assert.Equal(0, tenantBBatch.Matched);
        Assert.Equal(2, tenantBBatch.Unmatched);
        var tenantBLogs = await harness.Db.AttendanceDeviceLogs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantB)
            .ToListAsync();
        Assert.Equal(2, tenantBLogs.Count);
        Assert.All(tenantBLogs, x =>
        {
            Assert.Equal(deviceB.Id, x.DeviceId);
            Assert.Null(x.EmployeeId);
        });
        var storedB = await harness.Db.AttendanceDeviceConnections
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(x => x.Id == connectionB.Id);
        Assert.Equal("10.1.0.5", storedB.LastIpAddress);
        Assert.Equal(clock.UtcNow, storedB.LastSeenAtUtc);
    }
}

public sealed class AttendanceDeviceLogProcessingTests
{
    private static readonly DateTime Now = new(2032, 6, 1, 20, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime WorkDate = new(2032, 6, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Processes_logs_using_employee_then_biometric_mapping_then_employee_no_priority()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");

        var alice = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-001", "Alice", "One");
        var bob = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-002", "Bob", "Two");
        var device = AttendanceMachineTestData.AddDevice(harness, tenantId, "Gate 1", "GATE1");
        AttendanceMachineTestData.AddMapping(harness, tenantId, alice.Id, "BIO-1");
        await harness.Db.SaveChangesAsync();

        var byBiometric = AttendanceMachineTestData.AddLog(
            harness, tenantId, device.Id, "CheckIn", WorkDate.AddHours(9));
        byBiometric.BiometricId = "BIO-1";
        byBiometric.EmployeeNo = "EMP-002";

        var byEmployeeNo = AttendanceMachineTestData.AddLog(
            harness, tenantId, device.Id, "CheckIn", WorkDate.AddHours(9).AddMinutes(5));
        byEmployeeNo.EmployeeNo = "EMP-002";

        var biometricFallback = AttendanceMachineTestData.AddLog(
            harness, tenantId, device.Id, "CheckOut", WorkDate.AddHours(18));
        biometricFallback.BiometricId = "BIO-UNKNOWN";
        biometricFallback.EmployeeNo = "EMP-001";

        var unmatched = AttendanceMachineTestData.AddLog(
            harness, tenantId, device.Id, "CheckIn", WorkDate.AddHours(9).AddMinutes(15));
        unmatched.BiometricId = "BIO-UNMATCHED";

        var byExplicitId = AttendanceMachineTestData.AddLog(
            harness, tenantId, device.Id, "CheckOut", WorkDate.AddHours(17));
        byExplicitId.EmployeeId = bob.Id;
        byExplicitId.EmployeeNo = "EMP-001";
        byExplicitId.BiometricId = "BIO-1";

        await harness.Db.SaveChangesAsync();
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new AttendanceDeviceLogService(
            harness.Db,
            new AttendanceTestCurrentUser(actorId, tenantId),
            new AttendanceFixedClock(Now));

        var result = await service.ProcessAsync(new DeviceLogProcessRequest
        {
            FromDate = WorkDate,
            ToDate = WorkDate
        });

        Assert.Equal(5, result.TotalLogs);
        Assert.Equal(4, result.Processed);
        Assert.Equal(1, result.Failed);
        Assert.Equal(0, result.Skipped);

        var logs = await harness.Db.AttendanceDeviceLogs
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Id);

        Assert.Equal(alice.Id, logs[byBiometric.Id].EmployeeId);
        Assert.Equal("EMP-001", logs[byBiometric.Id].EmployeeNo);
        Assert.Equal("Processed", logs[byBiometric.Id].ProcessStatus);
        Assert.True(logs[byBiometric.Id].IsProcessed);

        Assert.Equal(bob.Id, logs[byEmployeeNo.Id].EmployeeId);
        Assert.Equal("Processed", logs[byEmployeeNo.Id].ProcessStatus);

        Assert.Equal(alice.Id, logs[biometricFallback.Id].EmployeeId);
        Assert.Equal("Processed", logs[biometricFallback.Id].ProcessStatus);

        Assert.Null(logs[unmatched.Id].EmployeeId);
        Assert.False(logs[unmatched.Id].IsProcessed);
        Assert.Equal("Failed", logs[unmatched.Id].ProcessStatus);
        Assert.Contains("matched", logs[unmatched.Id].ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(Now, logs[unmatched.Id].ProcessedAt);

        Assert.Equal(bob.Id, logs[byExplicitId.Id].EmployeeId);
        Assert.Equal("Processed", logs[byExplicitId.Id].ProcessStatus);

        var punches = await harness.Db.AttendancePunches.AsNoTracking().ToListAsync();
        Assert.Equal(4, punches.Count);
        Assert.Equal(2, punches.Count(x => x.EmployeeId == alice.Id));
        Assert.Equal(2, punches.Count(x => x.EmployeeId == bob.Id));
        Assert.All(punches, x =>
        {
            Assert.Equal(tenantId, x.TenantId);
            Assert.Equal(device.Id, x.DeviceId);
            Assert.Equal(AttendanceSourceValues.DeviceLog, x.Source);
        });

        var records = await harness.Db.AttendanceRecords.AsNoTracking()
            .ToDictionaryAsync(x => x.EmployeeId);
        Assert.Equal(AttendanceStatusValues.Present, records[alice.Id].Status);
        Assert.Equal(AttendanceSourceValues.DeviceLog, records[alice.Id].Source);
        Assert.Equal(WorkDate.AddHours(9), records[alice.Id].CheckInTime);
        Assert.Equal(WorkDate.AddHours(18), records[alice.Id].CheckOutTime);
        Assert.Equal(AttendanceStatusValues.Present, records[bob.Id].Status);
        Assert.Equal(WorkDate.AddHours(9).AddMinutes(5), records[bob.Id].CheckInTime);
        Assert.Equal(WorkDate.AddHours(17), records[bob.Id].CheckOutTime);

        // Mapping the failed log's biometric ID lets retry processing succeed.
        AttendanceMachineTestData.AddMapping(harness, tenantId, bob.Id, "BIO-UNMATCHED");
        await harness.Db.SaveChangesAsync();

        var retry = await service.ProcessAsync(new DeviceLogProcessRequest
        {
            FromDate = WorkDate,
            ToDate = WorkDate
        });
        Assert.Equal(1, retry.TotalLogs);
        Assert.Equal(1, retry.Processed);
        Assert.Equal(0, retry.Failed);

        var retried = await harness.Db.AttendanceDeviceLogs.AsNoTracking()
            .SingleAsync(x => x.Id == unmatched.Id);
        Assert.Equal(bob.Id, retried.EmployeeId);
        Assert.Equal("Processed", retried.ProcessStatus);
        Assert.Null(retried.ErrorMessage);
        Assert.Equal(5, await harness.Db.AttendancePunches.AsNoTracking().CountAsync());

        // A second log for an existing employee/time/punch type is skipped, not duplicated.
        var duplicateLog = AttendanceMachineTestData.AddLog(
            harness, tenantId, device.Id, "CheckOut", WorkDate.AddHours(17));
        duplicateLog.EmployeeId = bob.Id;
        await harness.Db.SaveChangesAsync();

        var duplicateResult = await service.ProcessAsync(new DeviceLogProcessRequest
        {
            FromDate = WorkDate,
            ToDate = WorkDate
        });
        Assert.Equal(1, duplicateResult.TotalLogs);
        Assert.Equal(0, duplicateResult.Processed);
        Assert.Equal(1, duplicateResult.Skipped);

        var skipped = await harness.Db.AttendanceDeviceLogs.AsNoTracking()
            .SingleAsync(x => x.Id == duplicateLog.Id);
        Assert.Equal("Skipped", skipped.ProcessStatus);
        Assert.True(skipped.IsProcessed);
        Assert.Contains("already exists", skipped.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(5, await harness.Db.AttendancePunches.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task ProcessIds_processes_only_the_requested_pending_log()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-001", "Alice", "One");
        var device = AttendanceMachineTestData.AddDevice(harness, tenantId, "Gate 1", "GATE1");

        var nextDay = WorkDate.AddDays(1);
        var target = AttendanceMachineTestData.AddLog(
            harness, tenantId, device.Id, "CheckIn", nextDay.AddHours(9));
        target.EmployeeId = employee.Id;
        var untouched = AttendanceMachineTestData.AddLog(
            harness, tenantId, device.Id, "CheckIn", nextDay.AddHours(9).AddMinutes(5));
        untouched.EmployeeId = employee.Id;
        await harness.Db.SaveChangesAsync();
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new AttendanceDeviceLogService(
            harness.Db,
            new AttendanceTestCurrentUser(Guid.NewGuid(), tenantId),
            new AttendanceFixedClock(Now));

        var result = await service.ProcessIdsAsync([target.Id]);
        Assert.Equal(1, result.TotalLogs);
        Assert.Equal(1, result.Processed);

        var targetAfter = await harness.Db.AttendanceDeviceLogs.AsNoTracking()
            .SingleAsync(x => x.Id == target.Id);
        var untouchedAfter = await harness.Db.AttendanceDeviceLogs.AsNoTracking()
            .SingleAsync(x => x.Id == untouched.Id);
        Assert.Equal("Processed", targetAfter.ProcessStatus);
        Assert.Equal("Pending", untouchedAfter.ProcessStatus);
        Assert.False(untouchedAfter.IsProcessed);

        var repeat = await service.ProcessIdsAsync([target.Id]);
        Assert.Equal(0, repeat.TotalLogs);
        Assert.Equal(0, repeat.Processed);

        var empty = await service.ProcessIdsAsync([]);
        Assert.Equal(0, empty.TotalLogs);
    }

    [Fact]
    public async Task Punch_machine_attendance_processes_pending_logs_with_biometric_mappings()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-001", "Alice", "One");
        var device = AttendanceMachineTestData.AddDevice(harness, tenantId, "Gate 1", "GATE1");
        AttendanceMachineTestData.AddMapping(harness, tenantId, employee.Id, "BIO-PM");

        var date = new DateTime(2032, 7, 1, 0, 0, 0, DateTimeKind.Utc);
        var checkIn = AttendanceMachineTestData.AddLog(
            harness, tenantId, device.Id, "CheckIn", date.AddHours(9));
        checkIn.BiometricId = "BIO-PM";
        var checkOut = AttendanceMachineTestData.AddLog(
            harness, tenantId, device.Id, "CheckOut", date.AddHours(17));
        checkOut.BiometricId = "BIO-PM";
        await harness.Db.SaveChangesAsync();
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new PunchMachineAttendanceService(
            harness.Db,
            new AttendanceTestCurrentUser(Guid.NewGuid(), tenantId),
            new AttendanceFixedClock(Now));

        var request = new PunchMachineAttendanceRequest
        {
            FromDate = date,
            ToDate = date,
            EmployeeId = employee.Id,
            ProcessPendingLogs = true
        };

        var result = await service.ProcessAsync(request);
        Assert.Equal(2, result.LogsProcessed);
        Assert.Equal(0, result.LogsFailed);
        Assert.Equal(0, result.LogsSkipped);
        Assert.Equal(2, result.PunchesFound);
        Assert.Equal(1, result.RecordsCreated);
        Assert.Equal(0, result.RecordsUpdated);
        Assert.Equal(0, result.RecordsSkipped);

        var logs = await harness.Db.AttendanceDeviceLogs.AsNoTracking().ToListAsync();
        Assert.All(logs, log =>
        {
            Assert.True(log.IsProcessed);
            Assert.Equal("Processed", log.ProcessStatus);
            Assert.Equal(employee.Id, log.EmployeeId);
        });

        var record = await harness.Db.AttendanceRecords.AsNoTracking().SingleAsync();
        Assert.Equal(employee.Id, record.EmployeeId);
        Assert.Equal(AttendanceStatusValues.Present, record.Status);
        Assert.Equal(AttendanceSourceValues.DeviceLog, record.Source);
        Assert.Equal(date.AddHours(9), record.CheckInTime);
        Assert.Equal(date.AddHours(17), record.CheckOutTime);

        var again = await service.ProcessAsync(request);
        Assert.Equal(0, again.LogsProcessed);
        Assert.Equal(2, again.PunchesFound);
        Assert.Equal(0, again.RecordsCreated);
        Assert.Equal(0, again.RecordsUpdated);
        Assert.Equal(1, again.RecordsSkipped);
    }
}

public sealed class AttendancePunchQueueServiceTests
{
    private static readonly DateTime Now = new(2032, 8, 5, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Queue_lists_unmatched_and_failed_logs_and_assigns_with_optional_mapping()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");

        var alice = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-001", "Alice", "One");
        var bob = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-002", "Bob", "Two");
        var deviceOne = AttendanceMachineTestData.AddDevice(harness, tenantId, "Gate 1", "GATE1");
        var deviceTwo = AttendanceMachineTestData.AddDevice(harness, tenantId, "Gate 2", "GATE2");
        var takenMapping = AttendanceMachineTestData.AddMapping(
            harness, tenantId, bob.Id, "BIO-TAKEN");

        var unmatched = AttendanceMachineTestData.AddLog(
            harness, tenantId, deviceOne.Id, "CheckIn",
            new DateTime(2032, 8, 1, 9, 0, 0, DateTimeKind.Utc));
        unmatched.BiometricId = "BIO-NEW";

        var noSave = AttendanceMachineTestData.AddLog(
            harness, tenantId, deviceOne.Id, "CheckIn",
            new DateTime(2032, 8, 2, 9, 0, 0, DateTimeKind.Utc));
        noSave.BiometricId = "BIO-NOSAVE";

        var matchedPending = AttendanceMachineTestData.AddLog(
            harness, tenantId, deviceOne.Id, "CheckIn",
            new DateTime(2032, 8, 1, 9, 30, 0, DateTimeKind.Utc));
        matchedPending.EmployeeNo = "EMP-001";

        var failed = AttendanceMachineTestData.AddLog(
            harness, tenantId, deviceOne.Id, "CheckIn",
            new DateTime(2032, 8, 1, 11, 0, 0, DateTimeKind.Utc));
        failed.BiometricId = "BIO-TAKEN";
        failed.ProcessStatus = "Failed";
        failed.ErrorMessage = "Earlier processing failed.";

        var processed = AttendanceMachineTestData.AddLog(
            harness, tenantId, deviceOne.Id, "CheckIn",
            new DateTime(2032, 8, 1, 8, 0, 0, DateTimeKind.Utc));
        processed.ProcessStatus = "Processed";
        processed.IsProcessed = true;

        var otherDevice = AttendanceMachineTestData.AddLog(
            harness, tenantId, deviceTwo.Id, "CheckIn",
            new DateTime(2032, 8, 3, 9, 0, 0, DateTimeKind.Utc));
        otherDevice.BiometricId = "BIO-OTHER";

        var reprocessTarget = AttendanceMachineTestData.AddLog(
            harness, tenantId, deviceOne.Id, "CheckIn",
            new DateTime(2032, 8, 5, 9, 0, 0, DateTimeKind.Utc));
        reprocessTarget.EmployeeNo = "EMP-002";

        await harness.Db.SaveChangesAsync();
        harness.TenantContext.SetTenant(tenantId, "acme");

        var currentUser = new AttendanceTestCurrentUser(actorId, tenantId);
        var clock = new AttendanceFixedClock(Now);
        var logService = new AttendanceDeviceLogService(harness.Db, currentUser, clock);
        var queue = new AttendancePunchQueueService(harness.Db, currentUser, clock, logService);

        var rows = await queue.GetQueueAsync(null, null, null);
        Assert.Equal(4, rows.Count);
        Assert.Contains(rows, x => x.Id == unmatched.Id && x.QueueReason == "Unmatched" &&
                                  x.DeviceName == "Gate 1" && x.BiometricId == "BIO-NEW");
        Assert.Contains(rows, x => x.Id == failed.Id && x.QueueReason == "Failed" &&
                                  x.ErrorMessage == "Earlier processing failed.");
        Assert.DoesNotContain(rows, x => x.Id == matchedPending.Id);
        Assert.DoesNotContain(rows, x => x.Id == processed.Id);
        Assert.DoesNotContain(rows, x => x.Id == reprocessTarget.Id);

        var byDevice = await queue.GetQueueAsync(deviceTwo.Id, null, null);
        Assert.Single(byDevice);
        Assert.Equal(otherDevice.Id, byDevice[0].Id);

        var byDate = await queue.GetQueueAsync(null, new DateTime(2032, 8, 2), new DateTime(2032, 8, 2));
        Assert.Single(byDate);
        Assert.Equal(noSave.Id, byDate[0].Id);

        var lookups = await queue.GetLookupsAsync();
        Assert.Contains(lookups.Employees, x => x.Id == alice.Id);
        Assert.Contains(lookups.Devices, x => x.Id == deviceOne.Id);

        // Saving a mapping that belongs to another employee is rejected without
        // modifying the punch or the existing mapping.
        var conflict = await Assert.ThrowsAsync<ValidationAppException>(() =>
            queue.AssignAndReprocessAsync(failed.Id, new AssignUnmatchedPunchRequest
            {
                EmployeeId = alice.Id,
                SaveBiometricMapping = true
            }));
        Assert.Contains("already mapped", string.Join(" ", conflict.Errors));

        var failedAfterConflict = await harness.Db.AttendanceDeviceLogs.AsNoTracking()
            .SingleAsync(x => x.Id == failed.Id);
        Assert.Null(failedAfterConflict.EmployeeId);
        Assert.Equal("Failed", failedAfterConflict.ProcessStatus);
        var mappingAfterConflict = await harness.Db.EmployeeBiometricMappings.AsNoTracking()
            .SingleAsync(x => x.Id == takenMapping.Id);
        Assert.Equal(bob.Id, mappingAfterConflict.EmployeeId);

        // Assigning a failed log to the employee who already owns the mapping
        // reprocesses it without creating a duplicate mapping.
        var sameMappingResult = await queue.AssignAndReprocessAsync(
            failed.Id,
            new AssignUnmatchedPunchRequest
            {
                EmployeeId = bob.Id,
                SaveBiometricMapping = true
            });
        Assert.True(sameMappingResult.Processed);
        Assert.False(sameMappingResult.MappingSaved);
        Assert.Equal("Processed", sameMappingResult.ProcessStatus);
        Assert.Equal(1, await harness.Db.EmployeeBiometricMappings.AsNoTracking()
            .CountAsync(x => x.BiometricId == "BIO-TAKEN"));

        // Assigning an unmatched punch and saving a new mapping processes it.
        var assigned = await queue.AssignAndReprocessAsync(
            unmatched.Id,
            new AssignUnmatchedPunchRequest
            {
                EmployeeId = alice.Id,
                SaveBiometricMapping = true
            });
        Assert.Equal(unmatched.Id, assigned.LogId);
        Assert.Equal(alice.Id, assigned.EmployeeId);
        Assert.Equal("EMP-001", assigned.EmployeeNo);
        Assert.True(assigned.MappingSaved);
        Assert.True(assigned.Processed);
        Assert.Equal("Processed", assigned.ProcessStatus);
        Assert.Contains("processed", assigned.Message, StringComparison.OrdinalIgnoreCase);

        var unmatchedAfter = await harness.Db.AttendanceDeviceLogs.AsNoTracking()
            .SingleAsync(x => x.Id == unmatched.Id);
        Assert.Equal(alice.Id, unmatchedAfter.EmployeeId);
        Assert.Equal("EMP-001", unmatchedAfter.EmployeeNo);
        Assert.Equal("Processed", unmatchedAfter.ProcessStatus);
        Assert.True(unmatchedAfter.IsProcessed);

        var savedMapping = await harness.Db.EmployeeBiometricMappings.AsNoTracking()
            .SingleAsync(x => x.BiometricId == "BIO-NEW");
        Assert.Equal(alice.Id, savedMapping.EmployeeId);
        Assert.Equal(tenantId, savedMapping.TenantId);
        Assert.Equal("Saved from unmatched punch queue.", savedMapping.Remarks);

        Assert.True(await harness.Db.AttendancePunches.AsNoTracking()
            .AnyAsync(x => x.EmployeeId == alice.Id && x.PunchTime == unmatched.PunchTime));

        // Reprocessing an already processed punch is rejected.
        var alreadyProcessed = await Assert.ThrowsAsync<ValidationAppException>(() =>
            queue.AssignAndReprocessAsync(unmatched.Id, new AssignUnmatchedPunchRequest
            {
                EmployeeId = bob.Id,
                SaveBiometricMapping = false
            }));
        Assert.Contains("already been processed", string.Join(" ", alreadyProcessed.Errors));

        // Without the save-mapping checkbox no mapping is created.
        var noSaveResult = await queue.AssignAndReprocessAsync(
            noSave.Id,
            new AssignUnmatchedPunchRequest
            {
                EmployeeId = bob.Id,
                SaveBiometricMapping = false
            });
        Assert.True(noSaveResult.Processed);
        Assert.False(noSaveResult.MappingSaved);
        Assert.False(await harness.Db.EmployeeBiometricMappings.AsNoTracking()
            .AnyAsync(x => x.BiometricId == "BIO-NOSAVE"));

        await Assert.ThrowsAsync<ValidationAppException>(() =>
            queue.AssignAndReprocessAsync(otherDevice.Id, new AssignUnmatchedPunchRequest
            {
                EmployeeId = Guid.NewGuid(),
                SaveBiometricMapping = false
            }));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            queue.AssignAndReprocessAsync(Guid.NewGuid(), new AssignUnmatchedPunchRequest
            {
                EmployeeId = alice.Id,
                SaveBiometricMapping = false
            }));

        var remaining = await queue.GetQueueAsync(null, null, null);
        Assert.Single(remaining);
        Assert.Equal(otherDevice.Id, remaining[0].Id);

        var finalAssign = await queue.AssignAndReprocessAsync(
            otherDevice.Id,
            new AssignUnmatchedPunchRequest
            {
                EmployeeId = alice.Id,
                SaveBiometricMapping = false
            });
        Assert.True(finalAssign.Processed);
        Assert.Empty(await queue.GetQueueAsync(null, null, null));

        // Batch reprocessing delegates to the standard device log pipeline.
        var reprocessResult = await queue.ReprocessAsync(new DeviceLogProcessRequest
        {
            FromDate = new DateTime(2032, 8, 5),
            ToDate = new DateTime(2032, 8, 5)
        });
        Assert.Equal(1, reprocessResult.TotalLogs);
        Assert.Equal(1, reprocessResult.Processed);
        var reprocessed = await harness.Db.AttendanceDeviceLogs.AsNoTracking()
            .SingleAsync(x => x.Id == reprocessTarget.Id);
        Assert.Equal("Processed", reprocessed.ProcessStatus);
        Assert.Equal(bob.Id, reprocessed.EmployeeId);
    }

    [Fact]
    public async Task Queue_hides_other_tenants_device_logs()
    {
        await using var harness = new TestHarness();
        var acmeId = Guid.NewGuid();
        var globexId = Guid.NewGuid();
        harness.AddTenant(acmeId, "acme");
        harness.AddTenant(globexId, "globex");

        var acmeDevice = AttendanceMachineTestData.AddDevice(harness, acmeId, "Acme Gate", "AG1");
        var globexDevice = AttendanceMachineTestData.AddDevice(harness, globexId, "Globex Gate", "GG1");
        var globexLog = AttendanceMachineTestData.AddLog(
            harness, globexId, globexDevice.Id, "CheckIn",
            new DateTime(2032, 8, 1, 9, 0, 0, DateTimeKind.Utc));
        globexLog.BiometricId = "BIO-GLOBEX";
        await harness.Db.SaveChangesAsync();

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeUser = new AttendanceTestCurrentUser(Guid.NewGuid(), acmeId);
        var clock = new AttendanceFixedClock(Now);
        var acmeQueue = new AttendancePunchQueueService(
            harness.Db,
            acmeUser,
            clock,
            new AttendanceDeviceLogService(harness.Db, acmeUser, clock));

        Assert.Empty(await acmeQueue.GetQueueAsync(null, null, null));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            acmeQueue.AssignAndReprocessAsync(globexLog.Id, new AssignUnmatchedPunchRequest
            {
                EmployeeId = Guid.NewGuid(),
                SaveBiometricMapping = false
            }));

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexUser = new AttendanceTestCurrentUser(Guid.NewGuid(), globexId);
        var globexQueue = new AttendancePunchQueueService(
            harness.Db,
            globexUser,
            clock,
            new AttendanceDeviceLogService(harness.Db, globexUser, clock));
        var globexRows = await globexQueue.GetQueueAsync(null, null, null);
        Assert.Single(globexRows);
        Assert.Equal(globexLog.Id, globexRows[0].Id);
        Assert.Equal("Globex Gate", globexRows[0].DeviceName);
    }
}

public sealed class DeviceConnectionServiceTests
{
    private static readonly DateTime Now = new(2032, 9, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Generates_replaces_and_revokes_hashed_device_connection_codes()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        var firstDevice = AttendanceMachineTestData.AddDevice(harness, tenantId, "Gate 1", "GATE1");
        firstDevice.Location = "Main Gate";
        var secondDevice = AttendanceMachineTestData.AddDevice(harness, tenantId, "Gate 2", "GATE2");
        await harness.Db.SaveChangesAsync();
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new DeviceConnectionService(
            harness.Db,
            new AttendanceTestCurrentUser(actorId, tenantId),
            new AttendanceFixedClock(Now));

        var initial = await service.GetAllAsync();
        Assert.Equal(2, initial.Count);
        Assert.Equal("Gate 1", initial[0].DeviceName);
        Assert.Equal("GATE1", initial[0].DeviceCode);
        Assert.Equal("Main Gate", initial[0].Location);
        Assert.True(initial[0].IsActive);
        Assert.False(initial[0].HasConnectionCode);
        Assert.Null(initial[0].ConnectionCodePrefix);
        Assert.False(initial[1].HasConnectionCode);

        var issued = await service.GenerateCodeAsync(firstDevice.Id);
        Assert.Equal(firstDevice.Id, issued.DeviceId);
        Assert.Equal("Gate 1", issued.DeviceName);
        Assert.Equal("GATE1", issued.DeviceCode);
        Assert.StartsWith("dev_", issued.ConnectionCode);
        Assert.Equal(AttendanceDeviceCode.ShortPrefix(issued.ConnectionCode), issued.ConnectionCodePrefix);
        Assert.Equal(AttendanceDeviceConnectionDefaults.PunchEndpoint, issued.PunchEndpoint);
        Assert.Equal(AttendanceDeviceConnectionDefaults.HeartbeatEndpoint, issued.HeartbeatEndpoint);
        Assert.Equal(AttendanceDeviceConnectionDefaults.HeaderName, issued.HeaderName);
        Assert.Contains("Copy it now", issued.Message, StringComparison.OrdinalIgnoreCase);

        var connections = await harness.Db.AttendanceDeviceConnections.AsNoTracking().ToListAsync();
        var connection = Assert.Single(connections);
        Assert.Equal(tenantId, connection.TenantId);
        Assert.Equal(firstDevice.Id, connection.DeviceId);
        Assert.Equal(AttendanceDeviceCode.Hash(issued.ConnectionCode), connection.ConnectionCodeHash);
        Assert.NotEqual(issued.ConnectionCode, connection.ConnectionCodeHash);
        Assert.True(connection.IsEnabled);
        Assert.Equal(issued.ConnectionCodePrefix, connection.ConnectionCodePrefix);
        Assert.Equal(Now, connection.CreationTime);

        var afterGenerate = await service.GetAllAsync();
        Assert.True(afterGenerate[0].HasConnectionCode);
        Assert.Equal(issued.ConnectionCodePrefix, afterGenerate[0].ConnectionCodePrefix);
        Assert.False(afterGenerate[1].HasConnectionCode);

        var reissued = await service.GenerateCodeAsync(firstDevice.Id);
        Assert.NotEqual(issued.ConnectionCode, reissued.ConnectionCode);
        Assert.Equal(1, await harness.Db.AttendanceDeviceConnections.CountAsync());

        var replaced = await harness.Db.AttendanceDeviceConnections.AsNoTracking().SingleAsync();
        Assert.Equal(AttendanceDeviceCode.Hash(reissued.ConnectionCode), replaced.ConnectionCodeHash);
        Assert.True(AttendanceDeviceCode.Matches(reissued.ConnectionCode, replaced.ConnectionCodeHash));
        Assert.False(AttendanceDeviceCode.Matches(issued.ConnectionCode, replaced.ConnectionCodeHash));
        Assert.Equal(reissued.ConnectionCodePrefix, replaced.ConnectionCodePrefix);

        var secondIssued = await service.GenerateCodeAsync(secondDevice.Id);
        Assert.True(AttendanceDeviceCode.Matches(
            secondIssued.ConnectionCode,
            (await harness.Db.AttendanceDeviceConnections.AsNoTracking()
                .SingleAsync(x => x.DeviceId == secondDevice.Id)).ConnectionCodeHash));

        await service.RevokeCodeAsync(firstDevice.Id);
        var revoked = await harness.Db.AttendanceDeviceConnections.AsNoTracking()
            .SingleAsync(x => x.DeviceId == firstDevice.Id);
        Assert.False(revoked.IsEnabled);
        Assert.Equal(string.Empty, revoked.ConnectionCodeHash);
        Assert.Equal(string.Empty, revoked.ConnectionCodePrefix);

        var afterRevoke = await service.GetAllAsync();
        Assert.False(afterRevoke[0].HasConnectionCode);
        Assert.True(afterRevoke[1].HasConnectionCode);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GenerateCodeAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<NotFoundException>(() => service.RevokeCodeAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Connection_lists_and_actions_are_tenant_scoped()
    {
        await using var harness = new TestHarness();
        var acmeId = Guid.NewGuid();
        var globexId = Guid.NewGuid();
        harness.AddTenant(acmeId, "acme");
        harness.AddTenant(globexId, "globex");

        var acmeDevice = AttendanceMachineTestData.AddDevice(harness, acmeId, "Acme Gate", "AG1");
        var globexDevice = AttendanceMachineTestData.AddDevice(harness, globexId, "Globex Gate", "GG1");
        await harness.Db.SaveChangesAsync();

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeService = new DeviceConnectionService(
            harness.Db,
            new AttendanceTestCurrentUser(Guid.NewGuid(), acmeId),
            new AttendanceFixedClock(Now));
        await acmeService.GenerateCodeAsync(acmeDevice.Id);

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexService = new DeviceConnectionService(
            harness.Db,
            new AttendanceTestCurrentUser(Guid.NewGuid(), globexId),
            new AttendanceFixedClock(Now));

        var globexList = await globexService.GetAllAsync();
        Assert.Single(globexList);
        Assert.Equal("Globex Gate", globexList[0].DeviceName);
        Assert.False(globexList[0].HasConnectionCode);

        await Assert.ThrowsAsync<NotFoundException>(() => globexService.GenerateCodeAsync(acmeDevice.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => globexService.RevokeCodeAsync(acmeDevice.Id));

        var globexIssued = await globexService.GenerateCodeAsync(globexDevice.Id);
        Assert.StartsWith("dev_", globexIssued.ConnectionCode);
        var globexConnection = await harness.Db.AttendanceDeviceConnections.AsNoTracking()
            .SingleAsync(x => x.DeviceId == globexDevice.Id);
        Assert.Equal(globexId, globexConnection.TenantId);

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeList = await acmeService.GetAllAsync();
        Assert.Single(acmeList);
        Assert.Equal("Acme Gate", acmeList[0].DeviceName);
    }
}

public sealed class DeviceSyncStatusServiceTests
{
    private static readonly DateTime Now = new(2032, 10, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Overview_reports_online_offline_never_connected_and_log_counts()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.AddTenant(otherTenantId, "globex");

        var online = AttendanceMachineTestData.AddDevice(harness, tenantId, "Online Gate", "ONLINE");
        var offline = AttendanceMachineTestData.AddDevice(harness, tenantId, "Offline Gate", "OFFLINE");
        var never = AttendanceMachineTestData.AddDevice(harness, tenantId, "Never Gate", "NEVER");
        var notConfigured = AttendanceMachineTestData.AddDevice(harness, tenantId, "Unconfigured Gate", "NOCONF");
        var inactive = AttendanceMachineTestData.AddDevice(harness, tenantId, "Inactive Gate", "INACTIVE", isActive: false);
        var disabled = AttendanceMachineTestData.AddDevice(harness, tenantId, "Disabled Gate", "DISABLED");
        var globexDevice = AttendanceMachineTestData.AddDevice(harness, otherTenantId, "Globex Gate", "GLOBEX");
        await harness.Db.SaveChangesAsync();

        var onlineConnection = AttendanceMachineTestData.AddConnection(harness, tenantId, online.Id, "dev_online");
        onlineConnection.LastSeenAtUtc = Now.AddMinutes(-2);
        onlineConnection.LastPunchAtUtc = Now.AddMinutes(-5);
        onlineConnection.LastIpAddress = "10.0.0.1";

        var offlineConnection = AttendanceMachineTestData.AddConnection(harness, tenantId, offline.Id, "dev_offline");
        offlineConnection.LastSeenAtUtc = Now.AddMinutes(-30);
        offlineConnection.LastIpAddress = "10.0.0.2";

        AttendanceMachineTestData.AddConnection(harness, tenantId, never.Id, "dev_never");

        var disabledConnection = AttendanceMachineTestData.AddConnection(harness, tenantId, disabled.Id, "dev_disabled");
        disabledConnection.IsEnabled = false;
        disabledConnection.LastSeenAtUtc = Now.AddMinutes(-1);

        var inactiveConnection = AttendanceMachineTestData.AddConnection(harness, tenantId, inactive.Id, "dev_inactive");
        inactiveConnection.LastSeenAtUtc = Now.AddMinutes(-1);

        var globexConnection = AttendanceMachineTestData.AddConnection(
            harness, otherTenantId, globexDevice.Id, "dev_globex");
        globexConnection.LastSeenAtUtc = Now.AddMinutes(-5);

        var onlineLogTimes = new[]
        {
            Now.AddMinutes(-300),
            Now.AddMinutes(-240),
            Now.AddMinutes(-180),
            Now.AddMinutes(-120)
        };
        var onlinePending = AttendanceMachineTestData.AddLog(
            harness, tenantId, online.Id, "CheckIn", onlineLogTimes[0]);
        onlinePending.ProcessStatus = "Pending";
        var onlineFailed = AttendanceMachineTestData.AddLog(
            harness, tenantId, online.Id, "CheckIn", onlineLogTimes[1]);
        onlineFailed.ProcessStatus = "Failed";
        var onlineProcessed = AttendanceMachineTestData.AddLog(
            harness, tenantId, online.Id, "CheckIn", onlineLogTimes[2]);
        onlineProcessed.ProcessStatus = "Processed";
        onlineProcessed.IsProcessed = true;
        var onlineSkipped = AttendanceMachineTestData.AddLog(
            harness, tenantId, online.Id, "CheckIn", onlineLogTimes[3]);
        onlineSkipped.ProcessStatus = "Skipped";
        onlineSkipped.IsProcessed = true;

        var offlineLogTime = Now.AddMinutes(-360);
        var offlinePending = AttendanceMachineTestData.AddLog(
            harness, tenantId, offline.Id, "CheckIn", offlineLogTime);

        var notConfiguredLogTime = Now.AddMinutes(-420);
        var notConfiguredFailed = AttendanceMachineTestData.AddLog(
            harness, tenantId, notConfigured.Id, "CheckIn", notConfiguredLogTime);
        notConfiguredFailed.ProcessStatus = "Failed";

        var inactiveLogTime = Now.AddMinutes(-480);
        var inactiveProcessed = AttendanceMachineTestData.AddLog(
            harness, tenantId, inactive.Id, "CheckIn", inactiveLogTime);
        inactiveProcessed.ProcessStatus = "Processed";
        inactiveProcessed.IsProcessed = true;

        var globexLog = AttendanceMachineTestData.AddLog(
            harness, otherTenantId, globexDevice.Id, "CheckIn", Now.AddMinutes(-100));
        globexLog.ProcessStatus = "Pending";

        await harness.Db.SaveChangesAsync();
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new DeviceSyncStatusService(harness.Db, new AttendanceFixedClock(Now));
        var overview = await service.GetOverviewAsync();

        Assert.Equal(Now, overview.GeneratedAtUtc);
        Assert.Equal(AttendanceDeviceConnectionDefaults.OnlineThresholdMinutes, overview.OnlineThresholdMinutes);
        Assert.Equal(6, overview.TotalDevices);
        Assert.Equal(5, overview.ActiveDevices);
        Assert.Equal(1, overview.OnlineDevices);
        Assert.Equal(4, overview.OfflineDevices);
        Assert.Equal(1, overview.NeverConnectedDevices);
        Assert.Equal(2, overview.PendingPunches);
        Assert.Equal(2, overview.FailedPunches);
        Assert.Equal(6, overview.Devices.Count);
        Assert.DoesNotContain(overview.Devices, x => x.DeviceId == globexDevice.Id);

        var onlineRow = overview.Devices.Single(x => x.DeviceId == online.Id);
        Assert.Equal("Online Gate", onlineRow.DeviceName);
        Assert.Equal("ONLINE", onlineRow.DeviceCode);
        Assert.Equal("Biometric", onlineRow.DeviceType);
        Assert.True(onlineRow.IsActive);
        Assert.True(onlineRow.IsOnline);
        Assert.Equal("Online", onlineRow.ConnectionState);
        Assert.True(onlineRow.HasConnectionCode);
        Assert.Equal(onlineConnection.ConnectionCodePrefix, onlineRow.ConnectionCodePrefix);
        Assert.Equal(Now.AddMinutes(-2), onlineRow.LastSeenAtUtc);
        Assert.Equal(onlineLogTimes[3], onlineRow.LastDataReceivedAtUtc);
        Assert.Equal(Now.AddMinutes(-5), onlineRow.LastPunchAtUtc);
        Assert.Equal("10.0.0.1", onlineRow.LastIpAddress);
        Assert.Equal(4, onlineRow.TotalLogs);
        Assert.Equal(1, onlineRow.PendingLogs);
        Assert.Equal(1, onlineRow.FailedLogs);
        Assert.Equal(1, onlineRow.ProcessedLogs);
        Assert.Equal(1, onlineRow.SkippedLogs);

        var offlineRow = overview.Devices.Single(x => x.DeviceId == offline.Id);
        Assert.False(offlineRow.IsOnline);
        Assert.Equal("Offline", offlineRow.ConnectionState);
        Assert.Equal(Now.AddMinutes(-30), offlineRow.LastSeenAtUtc);
        Assert.Equal(offlineLogTime, offlineRow.LastDataReceivedAtUtc);
        Assert.Equal(offlineLogTime, offlineRow.LastPunchAtUtc);
        Assert.Equal("10.0.0.2", offlineRow.LastIpAddress);
        Assert.Equal(1, offlineRow.TotalLogs);
        Assert.Equal(1, offlineRow.PendingLogs);

        var neverRow = overview.Devices.Single(x => x.DeviceId == never.Id);
        Assert.False(neverRow.IsOnline);
        Assert.Equal("Never Connected", neverRow.ConnectionState);
        Assert.True(neverRow.HasConnectionCode);
        Assert.Null(neverRow.LastSeenAtUtc);
        Assert.Null(neverRow.LastDataReceivedAtUtc);
        Assert.Null(neverRow.LastPunchAtUtc);
        Assert.Equal(0, neverRow.TotalLogs);

        var notConfiguredRow = overview.Devices.Single(x => x.DeviceId == notConfigured.Id);
        Assert.False(notConfiguredRow.IsOnline);
        Assert.Equal("Not Configured", notConfiguredRow.ConnectionState);
        Assert.False(notConfiguredRow.HasConnectionCode);
        Assert.Equal(notConfiguredLogTime, notConfiguredRow.LastSeenAtUtc);
        Assert.Equal(notConfiguredLogTime, notConfiguredRow.LastDataReceivedAtUtc);
        Assert.Equal(notConfiguredLogTime, notConfiguredRow.LastPunchAtUtc);
        Assert.Equal(1, notConfiguredRow.TotalLogs);
        Assert.Equal(1, notConfiguredRow.FailedLogs);

        var inactiveRow = overview.Devices.Single(x => x.DeviceId == inactive.Id);
        Assert.False(inactiveRow.IsActive);
        Assert.False(inactiveRow.IsOnline);
        Assert.Equal("Inactive", inactiveRow.ConnectionState);
        Assert.Equal(Now.AddMinutes(-1), inactiveRow.LastSeenAtUtc);
        Assert.Equal(inactiveLogTime, inactiveRow.LastDataReceivedAtUtc);
        Assert.Equal(1, inactiveRow.TotalLogs);
        Assert.Equal(1, inactiveRow.ProcessedLogs);

        var disabledRow = overview.Devices.Single(x => x.DeviceId == disabled.Id);
        Assert.True(disabledRow.IsActive);
        Assert.False(disabledRow.IsOnline);
        Assert.False(disabledRow.HasConnectionCode);
        Assert.Equal("Not Configured", disabledRow.ConnectionState);
        Assert.Equal(Now.AddMinutes(-1), disabledRow.LastSeenAtUtc);

        // Another tenant sees only its own device; the exact threshold is online.
        harness.TenantContext.SetTenant(otherTenantId, "globex");
        var globexOverview = await service.GetOverviewAsync();
        Assert.Equal(1, globexOverview.TotalDevices);
        Assert.Equal(1, globexOverview.OnlineDevices);
        Assert.Equal(0, globexOverview.OfflineDevices);
        Assert.Equal(1, globexOverview.PendingPunches);
        Assert.Equal(globexDevice.Id, globexOverview.Devices.Single().DeviceId);
        Assert.Equal("Online", globexOverview.Devices.Single().ConnectionState);
    }
}

internal static class AttendanceMachineTestData
{
    public static Employee AddEmployee(
        TestHarness harness,
        Guid tenantId,
        string employeeNo,
        string firstName = "Test",
        string lastName = "Employee",
        bool isActive = true)
    {
        var employee = new Employee
        {
            TenantId = tenantId,
            EmployeeNo = employeeNo,
            FirstName = firstName,
            LastName = lastName,
            Email = $"{employeeNo.ToLowerInvariant()}@example.test",
            JoinedOn = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            EmploymentStatus = "Active",
            IsActive = isActive
        };
        harness.Db.Employees.Add(employee);
        return employee;
    }

    public static AttendanceDeviceSetup AddDevice(
        TestHarness harness,
        Guid tenantId,
        string name,
        string code,
        bool isActive = true)
    {
        var device = new AttendanceDeviceSetup
        {
            TenantId = tenantId,
            Name = name,
            Code = code,
            DeviceType = "Biometric",
            SerialNumber = $"SN-{code}",
            Location = "Main Gate",
            IsActive = isActive
        };
        harness.Db.AttendanceDevices.Add(device);
        return device;
    }

    public static EmployeeBiometricMapping AddMapping(
        TestHarness harness,
        Guid tenantId,
        Guid employeeId,
        string biometricId)
    {
        var mapping = new EmployeeBiometricMapping
        {
            TenantId = tenantId,
            EmployeeId = employeeId,
            BiometricId = biometricId,
            Remarks = "Test mapping"
        };
        harness.Db.EmployeeBiometricMappings.Add(mapping);
        return mapping;
    }

    public static AttendanceDeviceConnection AddConnection(
        TestHarness harness,
        Guid tenantId,
        Guid deviceId,
        string code)
    {
        var connection = new AttendanceDeviceConnection
        {
            TenantId = tenantId,
            DeviceId = deviceId,
            ConnectionCodeHash = AttendanceDeviceCode.Hash(code),
            ConnectionCodePrefix = AttendanceDeviceCode.ShortPrefix(code),
            IsEnabled = true
        };
        harness.Db.AttendanceDeviceConnections.Add(connection);
        return connection;
    }

    public static AttendanceDeviceLog AddLog(
        TestHarness harness,
        Guid tenantId,
        Guid deviceId,
        string punchType,
        DateTime punchTime)
    {
        var log = new AttendanceDeviceLog
        {
            TenantId = tenantId,
            DeviceId = deviceId,
            PunchTime = punchTime,
            PunchType = punchType,
            ProcessStatus = "Pending",
            IsProcessed = false
        };
        harness.Db.AttendanceDeviceLogs.Add(log);
        return log;
    }
}

internal sealed class AttendanceTestCurrentUser(Guid? userId, Guid? tenantId) : ICurrentUserService
{
    public Guid? UserId { get; } = userId;
    public string? UserName => "admin@example.test";
    public string? DisplayName => "Test Admin";
    public Guid? TenantId { get; } = tenantId;
    public string? TenantSlug => "acme";
    public bool IsHost => false;
    public bool IsAuthenticated => true;
}

internal sealed class AttendanceFixedClock(DateTime utcNow) : IDateTimeProvider
{
    public DateTime UtcNow { get; } = utcNow;
}

internal sealed class AttendanceMutableClock(DateTime utcNow) : IDateTimeProvider
{
    public DateTime UtcNow { get; set; } = utcNow;
}
