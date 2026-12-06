namespace MultiTERP.Domain.HRM.Events;

public sealed record EmployeeHiredEvent(Guid TenantId, Guid EmployeeId, DateTime OccurredAtUtc);
