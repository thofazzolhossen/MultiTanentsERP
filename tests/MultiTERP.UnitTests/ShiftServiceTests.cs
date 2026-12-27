using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using MultiTERP.Domain.HRM.Entities;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class ShiftServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Shift_crud_normalizes_codes_times_and_rejects_duplicates()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new ShiftService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(Now));

        var created = await service.CreateAsync(new ShiftRequest
        {
            Name = " Night Coverage ",
            Code = " night ",
            StartTime = new TimeSpan(22, 0, 0),
            EndTime = new TimeSpan(6, 0, 0),
            Description = "  Overnight support  ",
            IsActive = true
        });

        Assert.Equal("Night Coverage", created.Name);
        Assert.Equal("NIGHT", created.Code);
        Assert.Equal(new TimeSpan(22, 0, 0), created.StartTime);
        Assert.Equal(new TimeSpan(6, 0, 0), created.EndTime);
        Assert.Equal("Overnight support", created.Description);
        Assert.True(created.IsActive);
        Assert.Equal(Now, created.CreationTime);

        var duplicate = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(new ShiftRequest
            {
                Name = "Duplicate Shift",
                Code = "NIGHT",
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(17, 0, 0),
                IsActive = true
            }));
        Assert.Contains("already exists", string.Join(" ", duplicate.Errors));

        var modifierId = Guid.NewGuid();
        var updateService = new ShiftService(
            harness.Db,
            new FakeCurrentUser(modifierId, tenantId),
            new FixedClock(Now.AddHours(1)));

        await updateService.UpdateAsync(created.Id, new ShiftRequest
        {
            Name = "Overnight Coverage",
            Code = "night-2",
            StartTime = new TimeSpan(23, 0, 0),
            EndTime = new TimeSpan(7, 30, 0),
            Description = "   ",
            IsActive = false
        });

        var updated = await service.GetAsync(created.Id);
        Assert.NotNull(updated);
        Assert.Equal("Overnight Coverage", updated!.Name);
        Assert.Equal("NIGHT-2", updated.Code);
        Assert.Equal(new TimeSpan(23, 0, 0), updated.StartTime);
        Assert.Equal(new TimeSpan(7, 30, 0), updated.EndTime);
        Assert.Null(updated.Description);
        Assert.False(updated.IsActive);

        await updateService.DeleteAsync(created.Id);
        Assert.Null(await service.GetAsync(created.Id));
        Assert.Empty(await service.GetAllAsync());
    }

    [Fact]
    public async Task Shift_validates_times_and_codes_are_unique_per_tenant()
    {
        await using var harness = new TestHarness();
        var acmeId = Guid.NewGuid();
        var globexId = Guid.NewGuid();
        harness.AddTenant(acmeId, "acme");
        harness.AddTenant(globexId, "globex");

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeService = new ShiftService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), acmeId),
            new FixedClock(Now));

        var missingStart = await Assert.ThrowsAsync<ValidationAppException>(() =>
            acmeService.CreateAsync(new ShiftRequest
            {
                Name = "Missing Start",
                Code = "MS",
                EndTime = new TimeSpan(17, 0, 0),
                IsActive = true
            }));
        Assert.Contains("Start time is required", string.Join(" ", missingStart.Errors));

        var sameTimes = await Assert.ThrowsAsync<ValidationAppException>(() =>
            acmeService.CreateAsync(new ShiftRequest
            {
                Name = "Zero Length",
                Code = "ZL",
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(9, 0, 0),
                IsActive = true
            }));
        Assert.Contains("different", string.Join(" ", sameTimes.Errors));

        await acmeService.CreateAsync(new ShiftRequest
        {
            Name = "Acme Day",
            Code = "DAY",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(17, 0, 0),
            IsActive = true
        });

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexService = new ShiftService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), globexId),
            new FixedClock(Now));
        var globexShift = await globexService.CreateAsync(new ShiftRequest
        {
            Name = "Globex Day",
            Code = "DAY",
            StartTime = new TimeSpan(8, 0, 0),
            EndTime = new TimeSpan(16, 0, 0),
            IsActive = true
        });

        Assert.Equal("DAY", globexShift.Code);
        var globexList = await globexService.GetAllAsync();
        Assert.Single(globexList);
        Assert.DoesNotContain("Acme Day", globexList.Select(x => x.Name));
    }

    [Fact]
    public async Task Shift_delete_is_blocked_when_attendance_records_reference_it()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new ShiftService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), tenantId),
            new FixedClock(Now));
        var shift = await service.CreateAsync(new ShiftRequest
        {
            Name = "Day Shift",
            Code = "DAY",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(17, 0, 0),
            IsActive = true
        });
        var employee = AttendanceMachineTestData.AddEmployee(harness, tenantId, "EMP-LINK", "Linked", "Worker");
        harness.Db.AttendanceRecords.Add(new AttendanceRecord
        {
            TenantId = tenantId,
            EmployeeId = employee.Id,
            ShiftId = shift.Id,
            ShiftName = shift.Name,
            ShiftCode = shift.Code,
            ShiftStartTime = shift.StartTime,
            ShiftEndTime = shift.EndTime,
            AttendanceDate = Now.Date,
            Status = AttendanceStatusValues.Present,
            Source = AttendanceSourceValues.Manual
        });
        await harness.Db.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.DeleteAsync(shift.Id));
        Assert.Contains("attendance", string.Join(" ", exception.Errors));
        Assert.NotNull(await service.GetAsync(shift.Id));
    }

    private sealed class FakeCurrentUser(Guid? userId, Guid? tenantId) : ICurrentUserService
    {
        public Guid? UserId { get; } = userId;
        public string? UserName => "admin@example.test";
        public string? DisplayName => "Test Admin";
        public Guid? TenantId { get; } = tenantId;
        public string? TenantSlug => "acme";
        public bool IsHost => false;
        public bool IsAuthenticated => true;
    }

    private sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }
}
