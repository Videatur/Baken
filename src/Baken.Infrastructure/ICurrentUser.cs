namespace Baken.Infrastructure;

/// <summary>Who is behind the current unit of work. Decides which rows are visible and whose name ends up in the audit trail.</summary>
public interface ICurrentUser
{
    /// <summary>Null for work that belongs to no company, such as migrations and the outbox dispatcher.</summary>
    Guid? TenantId { get; }

    /// <summary>Name shown next to changes.</summary>
    string Name { get; }

    /// <summary>Object id from Entra ID; names can change or occur twice, this can't.</summary>
    string Id { get; }
}
