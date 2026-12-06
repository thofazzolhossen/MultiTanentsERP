namespace MultiTERP.Domain.Common;

/// <summary>
/// Marker for records that are isolated per tenant. Query filters and
/// the audit interceptor use this contract.
/// </summary>
public interface ITenantEntity
{
    Guid TenantId { get; set; }
}

public interface ISoftDelete
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAtUtc { get; set; }
}
