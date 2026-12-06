using MultiTERP.Application.Administration.Interfaces;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Administration.Entities;

namespace MultiTERP.Application.Administration.Services;

public sealed class AuditService : IAuditService
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly ICurrentUserService _currentUser;

    public AuditService(IApplicationDbContext db, IDateTimeProvider clock, ICurrentUserService currentUser)
    {
        _db = db;
        _clock = clock;
        _currentUser = currentUser;
    }

    public Task LogAsync(
        Guid? actorId,
        Guid? tenantId,
        string action,
        string entityName,
        string? entityId = null,
        string? details = null,
        CancellationToken cancellationToken = default)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenantId,
            UserId = actorId,
            UserName = _currentUser.UserName ?? actorId?.ToString() ?? "system",
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Details = details,
            TimestampUtc = _clock.UtcNow
        });

        return Task.CompletedTask;
    }
}
