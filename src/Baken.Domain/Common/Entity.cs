namespace Baken.Domain.Common;

/// <summary>
/// Base class for everything a tenant stores. The tenant id is on every row, children included,
/// because SQL Server's row-level security filters each table on its own.
/// </summary>
public abstract class Entity
{
    /// <summary>Known before saving, so children and events can refer to it right away.</summary>
    public Guid Id { get; protected init; } = Guid.CreateVersion7();

    /// <summary>The company that owns this row: its Entra ID directory id.</summary>
    public Guid TenantId { get; protected init; }
}
