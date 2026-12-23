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
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmCompanySetup, enabled: false);
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmBranchSetup, enabled: false);
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmDepartmentSetup, enabled: false);
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmSectionSetup, enabled: false);
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmDesignationSetup, enabled: false);
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmJobGradeSetup, enabled: false);
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmEmployeeTypeSetup, enabled: false);
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmShiftManagement, enabled: false);
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmEmployeeEntry, enabled: false);
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmEmployeeInformation, enabled: false);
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

        // The host did not enable the Company Setup page, so even a role grant would not help.
        Assert.False(snapshot.Can(PageKeys.HrmCompanySetup, CrudAction.Read));
        Assert.False(await service.HasPermissionAsync(userId, PageKeys.HrmCompanySetup, CrudAction.Read));
        Assert.False(snapshot.Can(PageKeys.HrmDepartmentSetup, CrudAction.Read));
        Assert.False(snapshot.Can(PageKeys.HrmSectionSetup, CrudAction.Read));
        Assert.False(snapshot.Can(PageKeys.HrmDesignationSetup, CrudAction.Read));
        Assert.False(snapshot.Can(PageKeys.HrmJobGradeSetup, CrudAction.Read));
        Assert.False(snapshot.Can(PageKeys.HrmEmployeeTypeSetup, CrudAction.Read));
        Assert.False(snapshot.Can(PageKeys.HrmShiftManagement, CrudAction.Read));
        Assert.False(snapshot.Can(PageKeys.HrmEmployeeEntry, CrudAction.Read));
        Assert.False(snapshot.Can(PageKeys.HrmEmployeeInformation, CrudAction.Read));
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
        harness.EnablePage(tenantId, ModuleKeys.Hrm, PageKeys.HrmCompanySetup, enabled: true);
        harness.AddUser(userId, tenantId, isHost: false);
        harness.Db.Roles.Add(adminRole);
        harness.Db.UserRoles.Add(new UserRole { UserId = userId, RoleId = adminRole.Id, TenantId = tenantId });
        await harness.Db.SaveChangesAsync();

        harness.TenantContext.SetTenant(tenantId, "contoso");
        var service = new PermissionService(harness.Db);
        var snapshot = await service.GetSnapshotAsync(userId);

        Assert.True(snapshot.Can(PageKeys.HrmCompanySetup, CrudAction.Full));

        // Host pages stay unavailable to tenant users even for a tenant admin.
        Assert.False(snapshot.Can(PageKeys.HostTenants, CrudAction.Read));
    }

    [Fact]
    public async Task Admin_only_pages_are_granted_to_tenant_admins_only()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        var adminRole = new AppRole
        {
            TenantId = tenantId,
            Name = SystemRoleNames.TenantAdmin,
            NormalizedName = SystemRoleNames.TenantAdmin.ToUpperInvariant(),
            IsSystem = true
        };

        harness.AddTenant(tenantId, "contoso");
        harness.EnablePage(tenantId, ModuleKeys.Crm, PageKeys.CrmDashboard, enabled: true);
        harness.EnablePage(tenantId, ModuleKeys.Crm, PageKeys.CrmSalesExecutiveDashboard, enabled: true);
        harness.AddUser(sellerId, tenantId, isHost: false);
        harness.AddUser(adminId, tenantId, isHost: false);
        harness.Db.Roles.Add(adminRole);
        harness.Db.UserRoles.Add(new UserRole { UserId = adminId, RoleId = adminRole.Id, TenantId = tenantId });
        harness.Db.UserPermissions.Add(new UserPermission
        {
            TenantId = tenantId,
            UserId = sellerId,
            PageKey = PageKeys.CrmDashboard,
            CanCreate = true,
            CanRead = true,
            CanUpdate = true,
            CanDelete = true
        });
        harness.Db.UserPermissions.Add(new UserPermission
        {
            TenantId = tenantId,
            UserId = sellerId,
            PageKey = PageKeys.CrmSalesExecutiveDashboard,
            CanRead = true
        });
        await harness.Db.SaveChangesAsync();

        harness.TenantContext.SetTenant(tenantId, "contoso");
        var service = new PermissionService(harness.Db);

        var seller = await service.GetSnapshotAsync(sellerId);
        Assert.False(seller.IsTenantAdmin);
        Assert.False(seller.Can(PageKeys.CrmDashboard, CrudAction.Read));
        Assert.False(seller.Can(PageKeys.CrmDashboard, CrudAction.Create));
        Assert.True(seller.Can(PageKeys.CrmSalesExecutiveDashboard, CrudAction.Read));

        var admin = await service.GetSnapshotAsync(adminId);
        Assert.True(admin.IsTenantAdmin);
        Assert.True(admin.Can(PageKeys.CrmDashboard, CrudAction.Full));
        Assert.True(admin.Can(PageKeys.CrmSalesExecutiveDashboard, CrudAction.Full));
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
