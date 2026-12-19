using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Administration.DTOs;
using MultiTERP.Application.Administration.Interfaces;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Shared.Utilities;

namespace MultiTERP.Application.Administration.Services;

public sealed class AuthenticationService : IAuthenticationService
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IDateTimeProvider _clock;

    public AuthenticationService(
        IApplicationDbContext db,
        IPasswordHasher passwordHasher,
        IDateTimeProvider clock)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _clock = clock;
    }

    public async Task<AuthenticatedUser?> ValidateCredentialsAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.NormalizeEmail();
        var slug = string.IsNullOrWhiteSpace(request.TenantSlug)
            ? null
            : request.TenantSlug.ToSlug();

        var tenant = default(Tenant);

        if (slug is not null)
        {
            tenant = await _db.Tenants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Slug == slug && !t.IsDeleted, cancellationToken);

            if (tenant is null || !tenant.IsActive)
            {
                return null;
            }
        }

        var query = _db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => u.NormalizedEmail == email && u.IsActive && !u.IsDeleted);

        var user = slug is not null
            ? await query.FirstOrDefaultAsync(u => u.TenantId == tenant!.Id && !u.IsHost, cancellationToken)
            : await query.FirstOrDefaultAsync(u => u.IsHost && u.TenantId == null, cancellationToken);

        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return null;
        }

        if (user.TenantId is Guid tenantId)
        {
            tenant ??= await _db.Tenants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == tenantId && !t.IsDeleted, cancellationToken);

            if (tenant is null || !tenant.IsActive)
            {
                return null;
            }
        }

        var roleIds = await _db.UserRoles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => r.UserId == user.Id)
            .Select(r => r.RoleId)
            .ToListAsync(cancellationToken);

        var roles = await _db.Roles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => roleIds.Contains(r.Id) && !r.IsDeleted)
            .Select(r => r.Name)
            .ToListAsync(cancellationToken);

        var trackedUser = await _db.Users
            .IgnoreQueryFilters()
            .FirstAsync(u => u.Id == user.Id, cancellationToken);

        trackedUser.LastLoginAtUtc = _clock.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        return new AuthenticatedUser(
            user.Id,
            user.Email,
            user.DisplayName,
            user.IsHost,
            user.TenantId,
            tenant?.Slug,
            tenant?.Name,
            roles,
            user.ProfileImagePath);
    }
}
