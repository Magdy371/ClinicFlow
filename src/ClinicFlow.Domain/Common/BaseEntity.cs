namespace ClinicFlow.Domain.Common;

/// <summary>
/// Base entity using time-ordered UUIDv7 keys for PostgreSQL B-Tree index locality
/// (avoids random UUIDv4 page splits and index bloat).
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();
}
