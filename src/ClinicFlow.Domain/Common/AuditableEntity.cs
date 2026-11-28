namespace ClinicFlow.Domain.Common;

/// <summary>
/// Auditable & soft-deletable entity with PostgreSQL xmin optimistic concurrency token.
/// </summary>
public abstract class AuditableEntity : BaseEntity
{
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string CreatedBy { get; set; } = "system";
    public DateTimeOffset? UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }

    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAtUtc { get; private set; }
    public string? DeletedBy { get; private set; }

    /// <summary>
    /// Mapped to PostgreSQL system column 'xmin' for zero-overhead optimistic concurrency control.
    /// </summary>
    public uint Version { get; set; }

    public void SoftDelete(string actor)
    {
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedAtUtc = DateTimeOffset.UtcNow;
        DeletedBy = actor;
    }

    public void Restore()
    {
        IsDeleted = false;
        DeletedAtUtc = null;
        DeletedBy = null;
    }
}
