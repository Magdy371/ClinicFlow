using System.Text.Json;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Common;
using ClinicFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ClinicFlow.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Automatically stamps audit metadata and writes append-only compliance AuditLogs
/// inside the same PostgreSQL transaction as the domain write.
/// </summary>
public sealed class AuditableEntityInterceptor(ICurrentUserService currentUser) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not ClinicFlowDbContext db)
            return base.SavingChangesAsync(eventData, result, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var actor = currentUser.Email;
        var auditEntries = new List<AuditLog>();

        foreach (var entry in db.ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State is EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = now;
                entry.Entity.CreatedBy = actor;
            }
            else if (entry.State is EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = now;
                entry.Entity.UpdatedBy = actor;
            }

            if (entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            {
                var changes = entry.Properties
                    .Where(p => entry.State == EntityState.Added || p.IsModified)
                    .Where(p => p.Metadata.Name is not nameof(User.PasswordHash))
                    .ToDictionary(
                        p => p.Metadata.Name,
                        p => new { Old = entry.State == EntityState.Added ? null : p.OriginalValue, New = p.CurrentValue });

                auditEntries.Add(new AuditLog
                {
                    TimestampUtc = now,
                    ClinicId = currentUser.ClinicId,
                    UserId = currentUser.UserId,
                    UserEmail = actor,
                    Action = entry.State.ToString().ToUpperInvariant(),
                    EntityName = entry.Metadata.ClrType.Name,
                    EntityId = entry.Entity.Id.ToString(),
                    ChangesJson = JsonSerializer.Serialize(changes)
                });
            }
        }

        if (auditEntries.Count > 0)
            db.AuditLogs.AddRange(auditEntries);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
