namespace MultiTERP.Domain.CRM.Events;

public sealed record CustomerCreatedEvent(Guid TenantId, Guid CustomerId, string Name, DateTime OccurredAtUtc);
