using MultiTERP.Application.Administration.DTOs;

namespace MultiTERP.Application.Administration.Interfaces;

public interface ITenantManagementService
{
    Task<IReadOnlyList<TenantDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<TenantDto?> GetAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<string?> GetTenantLogoPathAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<TenantDto> CreateAsync(CreateTenantRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<TenantDto> UpdateAsync(UpdateTenantRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task SetActiveAsync(Guid tenantId, bool isActive, Guid actorId, CancellationToken cancellationToken = default);

    Task<TenantAccessDto> GetAccessAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task SaveAccessAsync(SaveTenantAccessRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task ApplyModuleToAllTenantsAsync(string moduleKey, bool enabled, Guid actorId, CancellationToken cancellationToken = default);
}

public interface IUserManagementService
{
    Task<IReadOnlyList<UserDto>> GetUsersAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<UserDto?> GetUserAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default);
    Task<string?> GetUserProfileImagePathAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserDto> CreateUserAsync(Guid tenantId, CreateTenantUserRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<UserDto> UpdateUserAsync(Guid tenantId, UpdateTenantUserRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task SetActiveAsync(Guid tenantId, Guid userId, bool isActive, Guid actorId, CancellationToken cancellationToken = default);
    Task DeleteUserAsync(Guid tenantId, Guid userId, Guid actorId, CancellationToken cancellationToken = default);

    Task<PermissionMatrixDto> GetPermissionMatrixAsync(Guid actorId, Guid userId, CancellationToken cancellationToken = default);
    Task SaveUserPermissionsAsync(Guid actorId, SaveUserPermissionsRequest request, CancellationToken cancellationToken = default);
}

public interface IAuthenticationService
{
    Task<AuthenticatedUser?> ValidateCredentialsAsync(LoginRequest request, CancellationToken cancellationToken = default);
}

public interface IAuditService
{
    Task LogAsync(
        Guid? actorId,
        Guid? tenantId,
        string action,
        string entityName,
        string? entityId = null,
        string? details = null,
        CancellationToken cancellationToken = default);
}
