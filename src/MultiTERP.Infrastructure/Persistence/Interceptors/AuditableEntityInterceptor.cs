using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Security;
using MultiTERP.Application.CRM;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Domain.Common;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Central place for audit stamping, soft deletes and tenant stamping.
/// Any ITenantEntity added without an explicit TenantId receives the ambient tenant;
/// if there is no tenant, the write fails rather than leaking a record into "no tenant".
/// </summary>
public sealed class AuditableEntityInterceptor : SaveChangesInterceptor
{
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly PermissionCache? _permissionCache;
    private readonly CrmDashboardCache? _dashboardCache;

    public AuditableEntityInterceptor(
        ITenantContext tenantContext,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        PermissionCache? permissionCache = null,
        CrmDashboardCache? dashboardCache = null)
    {
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _clock = clock;
        _permissionCache = permissionCache;
        _dashboardCache = dashboardCache;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = _clock.UtcNow;
        var actorId = _currentUser.UserId;
        var accessChanged = false;
        var crmChanged = false;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State != EntityState.Unchanged)
            {
                if (entry.Entity is AppUser or AppRole or UserRole or RolePermission or UserPermission
                    or Tenant or TenantModule or TenantPage)
                {
                    accessChanged = true;
                }
                else if (entry.Entity is CrmLeads or LeadStages or LeadSources or LeadStageHistories
                         or MonthlyTargets)
                {
                    crmChanged = true;
                }
            }

            if (entry.Entity is AuditableEntity auditable)
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        if (auditable.CreationTime == default)
                        {
                            auditable.CreationTime = now;
                        }
                        auditable.CreatorId ??= actorId;
                        if (string.IsNullOrWhiteSpace(auditable.ConcurrencyStamp))
                        {
                            auditable.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                        }
                        break;

                    case EntityState.Modified:
                        auditable.LastModificationTime = now;
                        auditable.LastModifierId = actorId;
                        auditable.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                        break;

                    case EntityState.Deleted:
                        entry.State = EntityState.Modified;
                        auditable.IsDeleted = true;
                        auditable.DeleterId = actorId;
                        auditable.DeletionTime = now;
                        auditable.LastModificationTime = now;
                        auditable.LastModifierId = actorId;
                        auditable.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                        break;
                }
            }

            if (entry.State != EntityState.Added)
            {
                continue;
            }

            if (entry.Entity is ITenantEntity tenantEntity && tenantEntity.TenantId == Guid.Empty)
            {
                if (_tenantContext.TenantId is Guid tenantId)
                {
                    tenantEntity.TenantId = tenantId;
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Cannot add '{entry.Entity.GetType().Name}' without a tenant. " +
                        "Set TenantId explicitly when writing from the host context.");
                }
            }

            if (entry.Entity is AppUser user && !user.IsHost && user.TenantId is null &&
                _tenantContext.TenantId is Guid userTenantId)
            {
                user.TenantId = userTenantId;
            }

            if (entry.Entity is AppRole role && role.TenantId is null &&
                _tenantContext.TenantId is Guid roleTenantId)
            {
                role.TenantId = roleTenantId;
            }

            if (entry.Entity is UserRole userRole && userRole.TenantId is null &&
                _tenantContext.TenantId is Guid userRoleTenantId)
            {
                userRole.TenantId = userRoleTenantId;
            }

            if (entry.Entity is RolePermission rolePermission && rolePermission.TenantId is null &&
                _tenantContext.TenantId is Guid rolePermissionTenantId)
            {
                rolePermission.TenantId = rolePermissionTenantId;
            }

            if (entry.Entity is UserPermission userPermission && userPermission.TenantId is null &&
                _tenantContext.TenantId is Guid userPermissionTenantId)
            {
                userPermission.TenantId = userPermissionTenantId;
            }
        }

        if (accessChanged)
        {
            _permissionCache?.InvalidateAll();
        }

        if (crmChanged)
        {
            _dashboardCache?.Invalidate();
        }
    }
}
