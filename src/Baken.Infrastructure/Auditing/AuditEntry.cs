using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Baken.Infrastructure.Auditing;

public enum AuditAction
{
    Created,
    Updated,
    Deleted,
}

/// <summary>
/// One line of the audit trail. The table is an append-only ledger table: SQL Server refuses
/// to update or delete its rows, even for an administrator, and chains them with hashes.
/// </summary>
public sealed class AuditEntry
{
    public long Sequence { get; private init; }
    public required Guid TenantId { get; init; }
    public required DateTimeOffset OccurredAt { get; init; }
    public required string UserId { get; init; }
    public required string UserName { get; init; }
    public required AuditAction Action { get; init; }
    public required string EntityType { get; init; }
    public required string EntityId { get; init; }

    /// <summary>JSON object: field name to its old and new value.</summary>
    public required string Changes { get; init; }
}

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        // To read back identity values EF Core normally inserts several rows with one MERGE, and SQL Server
        // refuses MERGE on an append-only table. Without the OUTPUT clause it uses plain INSERTs.
        builder.ToTable("AuditTrail", table => table.UseSqlOutputClause(false));
        builder.HasKey(entry => entry.Sequence);
        builder.Property(entry => entry.UserId).HasMaxLength(100);
        builder.Property(entry => entry.UserName).HasMaxLength(200);
        builder.Property(entry => entry.EntityType).HasMaxLength(100);
        builder.Property(entry => entry.EntityId).HasMaxLength(100);
        builder.HasIndex(entry => new { entry.TenantId, entry.EntityId });
    }
}
