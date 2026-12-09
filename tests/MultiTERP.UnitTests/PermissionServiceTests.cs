using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Security;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Infrastructure.Persistence;
using MultiTERP.Shared.Constants;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class PermissionServiceTests
{
    [Fact]
    public async Task Direct_and_role_grants_are_unioned_per_page()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var role = new AppRole
        {
            TenantId = tenantId,
            Name = "Sales",
            NormalizedName = "SALES"
        };

        harness.AddTenant(tenantId, "acme");
        harness.EnablePage(tenantId, ModuleKeys.Crm, PageKeys.CrmCustomerTypes, enabled: true);
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmDepartments, enabled: false);
        harness.AddUser(userId, tenantId, isHost: false);
        harness.Db.Roles.Add(role);
        harness.Db.UserRoles.Add(new UserRole { UserId = userId, RoleId = role.Id, TenantId = tenantId });
        harness.Db.RolePermissions.Add(new RolePermission
        {
            TenantId = tenantId,
            RoleId = role.Id,
            PageKey = PageKeys.CrmCustomerTypes,
            CanRead = true
        });
        harness.Db.UserPermissions.Add(new UserPermission
        {
            TenantId = tenantId,
            UserId = userId,
            PageKey = PageKeys.CrmCustomerTypes,
            CanCreate = true
        });
        await harness.Db.SaveChangesAsync();

        harness.TenantContext.SetTenant(tenantId, "acme");
        var service = new PermissionService(harness.Db);
        var snapshot = await service.GetSnapshotAsync(userId);

        Assert.True(snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Create));
        Assert.True(snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Read));
        Assert.False(snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Update));
        Assert.False(snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Delete));

        // The host did not enable the Departments page, so even a role grant would not help.
        Assert.False(snapshot.Can(PageKeys.HrmDepartments, CrudAction.Read));
        Assert.False(await service.HasPermissionAsync(userId, PageKeys.HrmDepartments, CrudAction.Read));
    }

    [Fact]
    public async Task Tenant_admin_gets_full_crud_on_host_enabled_pages()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var adminRole = new AppRole
        {
            TenantId = tenantId,
            Name = SystemRoleNames.TenantAdmin,
            NormalizedName = SystemRoleNames.TenantAdmin.ToUpperInvariant(),
            IsSystem = true
        };

        harness.AddTenant(tenantId, "contoso");
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmEmployees, enabled: true);
        harness.AddUser(userId, tenantId, isHost: false);
        harness.Db.Roles.Add(adminRole);
        harness.Db.UserRoles.Add(new UserRole { UserId = userId, RoleId = adminRole.Id, TenantId = tenantId });
        await harness.Db.SaveChangesAsync();

        harness.TenantContext.SetTenant(tenantId, "contoso");
        var service = new PermissionService(harness.Db);
        var snapshot = await service.GetSnapshotAsync(userId);

        Assert.True(snapshot.Can(PageKeys.HrmEmployees, CrudAction.Full));

        // Host pages stay unavailable to tenant users even for a tenant admin.
        Assert.False(snapshot.Can(PageKeys.HostTenants, CrudAction.Read));
    }

    [Fact]
    public async Task Host_user_only_gets_host_pages_and_modules()
    {
        await using var harness = new TestHarness();
        var userId = Guid.NewGuid();
        harness.AddUser(userId, tenantId: null, isHost: true);
        await harness.Db.SaveChangesAsync();

        harness.TenantContext.SetHost();
        var service = new PermissionService(harness.Db);
        var snapshot = await service.GetSnapshotAsync(userId);

        Assert.True(snapshot.IsHost);
        Assert.True(snapshot.Can(PageKeys.HostTenants, CrudAction.Read));
        Assert.True(await service.IsModuleEnabledAsync(userId, ModuleKeys.Host));
        Assert.False(snapshot.Can(PageKeys.CrmCustomerTypes, CrudAction.Read));
        Assert.False(await service.IsModuleEnabledAsync(userId, ModuleKeys.Crm));
    }
}
