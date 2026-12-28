using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class DesignationServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Designation_crud_normalizes_codes_and_rejects_duplicates()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new DesignationService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(Now));

        var created = await service.CreateAsync(new DesignationRequest
        {
            Name = " Senior QA Engineer ",
            Code = " sr-qa ",
            Description = "  Release verification  ",
            IsActive = true
        });

        Assert.Equal("Senior QA Engineer", created.Name);
        Assert.Equal("SR-QA", created.Code);
        Assert.Equal("Release verification", created.Description);
        Assert.True(created.IsActive);
        Assert.Equal(Now, created.CreationTime);

        var duplicate = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(new DesignationRequest
            {
                Name = "Duplicate",
                Code = "SR-QA",
                IsActive = true
            }));
        Assert.Contains("already exists", string.Join(" ", duplicate.Errors));

        var modifierId = Guid.NewGuid();
        var updateService = new DesignationService(
            harness.Db,
            new FakeCurrentUser(modifierId, tenantId),
            new FixedClock(Now.AddHours(1)));

        await updateService.UpdateAsync(created.Id, new DesignationRequest
        {
            Name = "Principal QA Engineer",
            Code = "qa-lead",
            Description = "   ",
            IsActive = false
        });

        var updated = await service.GetAsync(created.Id);
        Assert.NotNull(updated);
        Assert.Equal("Principal QA Engineer", updated!.Name);
        Assert.Equal("QA-LEAD", updated.Code);
        Assert.Null(updated.Description);
        Assert.False(updated.IsActive);

        await updateService.DeleteAsync(created.Id);
        Assert.Null(await service.GetAsync(created.Id));
        Assert.Empty(await service.GetAllAsync());
    }

    [Fact]
    public async Task Designation_codes_are_unique_per_tenant()
    {
        await using var harness = new TestHarness();
        var acmeId = Guid.NewGuid();
        var globexId = Guid.NewGuid();
        harness.AddTenant(acmeId, "acme");
        harness.AddTenant(globexId, "globex");

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeService = new DesignationService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), acmeId),
            new FixedClock(Now));
        await acmeService.CreateAsync(new DesignationRequest
        {
            Name = "Acme Engineer",
            Code = "ENG",
            IsActive = true
        });

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexService = new DesignationService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), globexId),
            new FixedClock(Now));
        var globexDesignation = await globexService.CreateAsync(new DesignationRequest
        {
            Name = "Globex Engineer",
            Code = "ENG",
            IsActive = true
        });

        Assert.Equal("ENG", globexDesignation.Code);
        var globexList = await globexService.GetAllAsync();
        Assert.Single(globexList);
        Assert.DoesNotContain("Acme Engineer", globexList.Select(x => x.Name));
    }

    [Fact]
    public async Task Designation_create_and_update_persist_organization_scope()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new DesignationService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), tenantId),
            new FixedClock(Now));

        var branchId = Guid.NewGuid();
        var departmentId = Guid.NewGuid();
        var sectionId = Guid.NewGuid();
        var created = await service.CreateAsync(new DesignationRequest
        {
            Name = "Field Engineer",
            Code = "FE",
            BranchId = branchId,
            DepartmentId = departmentId,
            SectionId = sectionId,
            IsActive = true
        });

        harness.Db.ChangeTracker.Clear();
        var stored = await harness.Db.Designations.AsNoTracking().SingleAsync(x => x.Id == created.Id);
        Assert.Equal(branchId, stored.BranchId);
        Assert.Equal(departmentId, stored.DepartmentId);
        Assert.Equal(sectionId, stored.SectionId);

        var updatedBranchId = Guid.NewGuid();
        var updatedDepartmentId = Guid.NewGuid();
        var updatedSectionId = Guid.NewGuid();
        await service.UpdateAsync(created.Id, new DesignationRequest
        {
            Name = "Field Engineer",
            Code = "FE",
            BranchId = updatedBranchId,
            DepartmentId = updatedDepartmentId,
            SectionId = updatedSectionId,
            IsActive = true
        });

        harness.Db.ChangeTracker.Clear();
        stored = await harness.Db.Designations.AsNoTracking().SingleAsync(x => x.Id == created.Id);
        Assert.Equal(updatedBranchId, stored.BranchId);
        Assert.Equal(updatedDepartmentId, stored.DepartmentId);
        Assert.Equal(updatedSectionId, stored.SectionId);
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
