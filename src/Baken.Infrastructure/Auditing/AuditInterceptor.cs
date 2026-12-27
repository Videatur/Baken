using Baken.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Baken.Infrastructure.Auditing;

/// <summary>
/// Writes an audit entry for every change to a tenant's data, in the same transaction as the change.
/// It works on what EF Core is about to save, so a new feature is audited without anyone having to think of it.
/// </summary>
public sealed class AuditInterceptor(ICurrentUser user, TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        AddAuditEntries(eventData.Context!);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        AddAuditEntries(eventData.Context!);
        return ValueTask.FromResult(result);
    }

    private void AddAuditEntries(DbContext context)
    {
        var entries = context.ChangeTracker.Entries<Entity>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(Describe)
            .ToList();

        context.AddRange(entries);
    }

    private AuditEntry Describe(EntityEntry<Entity> entry) => new()
    {
        TenantId = entry.Entity.TenantId,
        OccurredAt = clock.GetUtcNow(),
        UserId = user.Id,
        UserName = user.Name,
        Action = ActionFor(entry.State),
        EntityType = entry.Metadata.ClrType.Name,
        EntityId = entry.Entity.Id.ToString(),
        Changes = ChangeDescriber.Describe(entry),
    };

    private static AuditAction ActionFor(EntityState state) => state switch
    {
        EntityState.Added => AuditAction.Created,
        EntityState.Deleted => AuditAction.Deleted,
        _ => AuditAction.Updated,
    };
}
