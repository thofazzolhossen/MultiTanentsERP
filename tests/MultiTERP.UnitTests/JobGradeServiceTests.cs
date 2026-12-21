using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class JobGradeServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Job_grade_crud_normalizes_codes_and_rejects_duplicates()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var service = new JobGradeService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(Now));

        var created = await service.CreateAsync(new JobGradeRequest
        {
            Name = " Senior Professional ",
            Code = " jg-4 ",
            Description = "  Experienced contributor  ",
            IsActive = true
        });

        Assert.Equal("Senior Professional", created.Name);
        Assert.Equal("JG-4", created.Code);
        Assert.Equal("Experienced contributor", created.Description);
        Assert.True(created.IsActive);
        Assert.Equal(Now, created.CreationTime);

        var duplicate = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(new JobGradeRequest
            {
                Name = "Duplicate Grade",
                Code = "JG-4",
                IsActive = true
            }));
        Assert.Contains("already exists", string.Join(" ", duplicate.Errors));

        var modifierId = Guid.NewGuid();
        var updateService = new JobGradeService(
            harness.Db,
            new FakeCurrentUser(modifierId, tenantId),
            new FixedClock(Now.AddHours(1)));

        await updateService.UpdateAsync(created.Id, new JobGradeRequest
        {
            Name = "Principal Professional",
            Code = "jg-5",
            Description = "   ",
            IsActive = false
        });

        var updated = await service.GetAsync(created.Id);
        Assert.NotNull(updated);
        Assert.Equal("Principal Professional", updated!.Name);
        Assert.Equal("JG-5", updated.Code);
        Assert.Null(updated.Description);
        Assert.False(updated.IsActive);

        await updateService.DeleteAsync(created.Id);
        Assert.Null(await service.GetAsync(created.Id));
        Assert.Empty(await service.GetAllAsync());
    }

    [Fact]
    public async Task Job_grade_codes_are_unique_per_tenant()
    {
        await using var harness = new TestHarness();
        var acmeId = Guid.NewGuid();
        var globexId = Guid.NewGuid();
        harness.AddTenant(acmeId, "acme");
        harness.AddTenant(globexId, "globex");

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeService = new JobGradeService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), acmeId),
            new FixedClock(Now));
        await acmeService.CreateAsync(new JobGradeRequest
        {
            Name = "Acme Grade",
            Code = "JG-1",
            IsActive = true
        });

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexService = new JobGradeService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), globexId),
            new FixedClock(Now));
        var globexGrade = await globexService.CreateAsync(new JobGradeRequest
        {
            Name = "Globex Grade",
            Code = "JG-1",
            IsActive = true
        });

        Assert.Equal("JG-1", globexGrade.Code);
        var globexList = await globexService.GetAllAsync();
        Assert.Single(globexList);
        Assert.DoesNotContain("Acme Grade", globexList.Select(x => x.Name));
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
