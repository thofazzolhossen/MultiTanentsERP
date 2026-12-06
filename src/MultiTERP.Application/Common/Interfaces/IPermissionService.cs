using MultiTERP.Application.Common.Models;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Common.Interfaces;

/// <summary>
/// Resolves the effective access for a user:
/// host page grants (per tenant) ∩ user CRUD grants (direct + roles).
/// </summary>
public interface IPermissionService
{
    Task<UserAccessSnapshot> GetSnapshotAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<bool> HasPermissionAsync(Guid userId, string pageKey, CrudAction action, CancellationToken cancellationToken = default);

    Task<bool> IsModuleEnabledAsync(Guid userId, string moduleKey, CancellationToken cancellationToken = default);
}
