using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using MultiTERP.Domain.HRM.Entities;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class DepartmentServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Department_crud_normalizes_codes_counts_employees_and_blocks_delete_when_in_use()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new DepartmentService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(Now));

        var created = await service.CreateAsync(new DepartmentRequest
        {
            Name = " Operations ",
            Code = " ops ",
            Description = "  Day-to-day operations  ",
            IsActive = true
        });

        Assert.Equal("Operations", created.Name);
        Assert.Equal("OPS", created.Code);
        Assert.Equal("Day-to-day operations", created.Description);
        Assert.True(created.IsActive);
        Assert.Equal(0, created.EmployeeCount);
        Assert.Equal(Now, created.CreationTime);

        var duplicate = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(new DepartmentRequest
            {
                Name = "Duplicate",
                Code = "OPS",
                IsActive = true
            }));
        Assert.Contains("already exists", string.Join(" ", duplicate.Errors));

        var employee = new Employee
        {
            TenantId = tenantId,
            EmployeeNo = "EMP-001",
            FirstName = "Alex",
            LastName = "Morgan",
            Email = "alex@acme.example",
            DepartmentId = created.Id,
            IsActive = true
        };
        harness.Db.Employees.Add(employee);
        await harness.Db.SaveChangesAsync();

        var loaded = await service.GetAsync(created.Id);
        Assert.NotNull(loaded);
        Assert.Equal(1, loaded!.EmployeeCount);

        var blockedDelete = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.DeleteAsync(created.Id));
        Assert.Contains("employees", string.Join(" ", blockedDelete.Errors));

        var section = new Section
        {
            TenantId = tenantId,
            DepartmentId = created.Id,
            Name = "Operations Support",
            Code = "OPS-SUP",
            IsActive = true
        };
        harness.Db.Sections.Add(section);
        await harness.Db.SaveChangesAsync();

        var blockedBySection = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.DeleteAsync(created.Id));
        Assert.Contains("sections", string.Join(" ", blockedBySection.Errors));

        employee.DepartmentId = null;
        harness.Db.Sections.Remove(section);
        await harness.Db.SaveChangesAsync();

        var modifierId = Guid.NewGuid();
        var updateService = new DepartmentService(
            harness.Db,
            new FakeCurrentUser(modifierId, tenantId),
            new FixedClock(Now.AddHours(1)));

        await updateService.UpdateAsync(created.Id, new DepartmentRequest
        {
            Name = "Finance",
            Code = "fin",
            Description = "   ",
            IsActive = false
        });

        var updated = await service.GetAsync(created.Id);
        Assert.NotNull(updated);
        Assert.Equal("Finance", updated!.Name);
        Assert.Equal("FIN", updated.Code);
        Assert.Null(updated.Description);
        Assert.False(updated.IsActive);

        await updateService.DeleteAsync(created.Id);
        Assert.Null(await service.GetAsync(created.Id));
        Assert.Empty(await service.GetAllAsync());
    }

    [Fact]
    public async Task Department_codes_are_unique_per_tenant()
    {
        await using var harness = new TestHarness();
        var acmeId = Guid.NewGuid();
        var globexId = Guid.NewGuid();
        harness.AddTenant(acmeId, "acme");
        harness.AddTenant(globexId, "globex");

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeService = new DepartmentService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), acmeId),
            new FixedClock(Now));
        await acmeService.CreateAsync(new DepartmentRequest
        {
            Name = "Acme Engineering",
            Code = "ENG",
            IsActive = true
        });

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexService = new DepartmentService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), globexId),
            new FixedClock(Now));
        var globexDepartment = await globexService.CreateAsync(new DepartmentRequest
        {
            Name = "Globex Engineering",
            Code = "ENG",
            IsActive = true
        });

        Assert.Equal("ENG", globexDepartment.Code);
        var globexList = await globexService.GetAllAsync();
        Assert.Single(globexList);
        Assert.DoesNotContain("Acme Engineering", globexList.Select(x => x.Name));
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
