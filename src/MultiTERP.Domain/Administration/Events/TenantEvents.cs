namespace MultiTERP.Domain.Administration.Events;

public sealed record TenantCreatedEvent(Guid TenantId, string Name, string Slug, DateTime OccurredAtUtc);

public sealed record TenantAccessChangedEvent(Guid TenantId, IReadOnlyCollection<string> EnabledModules, DateTime OccurredAtUtc);

public sealed record UserPermissionsChangedEvent(Guid TenantId, Guid UserId, DateTime OccurredAtUtc);
