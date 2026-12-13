namespace MultiTERP.Domain.Common;

/// <summary>
/// Base class for every persisted entity. Holds the audit, soft-delete and
/// concurrency metadata in one place so individual entities stay focused on
/// their own domain data.
/// </summary>
public abstract class AuditableEntity : BaseEntity, ISoftDelete
{
    /// <summary>Optimistic concurrency token, rotated on every write.</summary>
    public string ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>UTC timestamp of the insert.</summary>
    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    /// <summary>User who inserted the record.</summary>
    public Guid? CreatorId { get; set; }

    /// <summary>UTC timestamp of the last update.</summary>
    public DateTime? LastModificationTime { get; set; }

    /// <summary>User who performed the last update.</summary>
    public Guid? LastModifierId { get; set; }

    /// <summary>Soft-delete flag; queries filter deleted rows out.</summary>
    public bool IsDeleted { get; set; }

    /// <summary>User who soft-deleted the record.</summary>
    public Guid? DeleterId { get; set; }

    /// <summary>UTC timestamp of the soft delete.</summary>
    public DateTime? DeletionTime { get; set; }
}
