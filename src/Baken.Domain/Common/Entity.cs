namespace Baken.Domain.Common;

/// <summary>
/// Base class for everything a tenant stores. The tenant id is on every row, children included,
/// because SQL Server's row-level security filters each table on its own.
/// </summary>
public abstract class Entity
{
    /// <summary>Version 7 guids grow over time, so they don't fragment the clustered index.</summary>
    public Guid Id { get; protected init; } = Guid.CreateVersion7();

    /// <summary>The company that owns this row: its Entra ID directory id.</summary>
    public Guid TenantId { get; protected init; }
}
