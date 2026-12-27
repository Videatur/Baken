namespace Baken.Domain.Common;

/// <summary>
/// An entity that is loaded and saved as a whole, together with its children.
/// Domain events are collected here and written to the outbox when the changes are saved.
/// </summary>
public abstract class AggregateRoot : Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
}

/// <summary>Something that happened inside an aggregate and that other parts of the system may care about.</summary>
public interface IDomainEvent;
