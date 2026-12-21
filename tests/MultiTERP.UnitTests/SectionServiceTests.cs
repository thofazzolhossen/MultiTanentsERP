using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using MultiTERP.Domain.HRM.Entities;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class SectionServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Section_crud_normalizes_codes_links_departments_and_rejects_duplicates()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var department = new Department
        {
            TenantId = tenantId,
            Name = "Engineering",
            Code = "ENG",
            IsActive = true
        };
        harness.Db.Departments.Add(department);
        await harness.Db.SaveChangesAsync();

        var service = new SectionService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(Now));

        var created = await service.CreateAsync(new SectionRequest
        {
            DepartmentId = department.Id,
            Name = " Quality Assurance ",
            Code = " qa ",
            Description = "  Release verification  ",
            IsActive = true
        });

        Assert.Equal("Quality Assurance", created.Name);
        Assert.Equal("QA", created.Code);
        Assert.Equal("Release verification", created.Description);
        Assert.Equal(department.Id, created.DepartmentId);
        Assert.Equal("Engineering", created.DepartmentName);
        Assert.True(created.IsActive);
        Assert.Equal(Now, created.CreationTime);

        var duplicate = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(new SectionRequest
            {
                DepartmentId = department.Id,
                Name = "Duplicate",
                Code = "QA",
                IsActive = true
            }));
        Assert.Contains("already exists", string.Join(" ", duplicate.Errors));

        var missingDepartment = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(new SectionRequest
            {
                DepartmentId = Guid.NewGuid(),
                Name = "Orphan",
                Code = "ORPHAN",
                IsActive = true
            }));
        Assert.Contains("department", string.Join(" ", missingDepartment.Errors));

        var modifierId = Guid.NewGuid();
        var updateService = new SectionService(
            harness.Db,
            new FakeCurrentUser(modifierId, tenantId),
            new FixedClock(Now.AddHours(1)));

        await updateService.UpdateAsync(created.Id, new SectionRequest
        {
            DepartmentId = department.Id,
            Name = "Quality Engineering",
            Code = "qe",
            Description = "   ",
            IsActive = false
        });

        var updated = await service.GetAsync(created.Id);
        Assert.NotNull(updated);
        Assert.Equal("Quality Engineering", updated!.Name);
        Assert.Equal("QE", updated.Code);
        Assert.Null(updated.Description);
        Assert.False(updated.IsActive);
        Assert.Equal("Engineering", updated.DepartmentName);

        await updateService.DeleteAsync(created.Id);
        Assert.Null(await service.GetAsync(created.Id));
        Assert.Empty(await service.GetAllAsync());
    }

    [Fact]
    public async Task Section_codes_are_unique_per_tenant()
    {
        await using var harness = new TestHarness();
        var acmeId = Guid.NewGuid();
        var globexId = Guid.NewGuid();
        harness.AddTenant(acmeId, "acme");
        harness.AddTenant(globexId, "globex");

        var acmeDepartment = new Department
        {
            TenantId = acmeId,
            Name = "Acme Engineering",
            Code = "ENG",
            IsActive = true
        };
        var globexDepartment = new Department
        {
            TenantId = globexId,
            Name = "Globex Engineering",
            Code = "ENG",
            IsActive = true
        };
        harness.Db.Departments.AddRange(acmeDepartment, globexDepartment);
        await harness.Db.SaveChangesAsync();

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeService = new SectionService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), acmeId),
            new FixedClock(Now));
        await acmeService.CreateAsync(new SectionRequest
        {
            DepartmentId = acmeDepartment.Id,
            Name = "Acme QA",
            Code = "QA",
            IsActive = true
        });

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexService = new SectionService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), globexId),
            new FixedClock(Now));
        var globexSection = await globexService.CreateAsync(new SectionRequest
        {
            DepartmentId = globexDepartment.Id,
            Name = "Globex QA",
            Code = "QA",
            IsActive = true
        });

        Assert.Equal("QA", globexSection.Code);
        Assert.Equal("Globex Engineering", globexSection.DepartmentName);
        var globexList = await globexService.GetAllAsync();
        Assert.Single(globexList);
        Assert.DoesNotContain("Acme QA", globexList.Select(x => x.Name));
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
