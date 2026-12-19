using MultiTERP.Application.Administration.DTOs;
using MultiTERP.Domain.Administration.Entities;

namespace MultiTERP.Application.Administration.Mappings;

public static class AdministrationMappings
{
    public static UserDto ToDto(this AppUser user, IReadOnlyList<string> roles) =>
        new(user.Id, user.Email, user.DisplayName, user.IsActive, user.IsHost, roles, user.CreationTime,
            user.ProfileImagePath);

    public static TenantDto ToDto(this Tenant tenant, int userCount) =>
        new(tenant.Id, tenant.Name, tenant.Slug, tenant.IsActive, tenant.Plan, tenant.CreationTime, userCount,
            tenant.LogoPath);
}
