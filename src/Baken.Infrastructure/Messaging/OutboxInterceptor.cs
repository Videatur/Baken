using System.Text.Json;
using Baken.Contracts;
using Baken.Domain.Common;
using Baken.Domain.Incidents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Baken.Infrastructure.Messaging;

/// <summary>Turns the domain events of the aggregates being saved into outbox messages.</summary>
public sealed class OutboxInterceptor(TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        MoveEventsToOutbox(eventData.Context!);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        MoveEventsToOutbox(eventData.Context!);
        return ValueTask.FromResult(result);
    }

    private void MoveEventsToOutbox(DbContext context)
    {
        var aggregates = context.ChangeTracker.Entries<AggregateRoot>().Select(entry => entry.Entity).ToList();

        // Several events about the same incident in one save need only one message.
        var messages = aggregates.SelectMany(aggregate => aggregate.DomainEvents).Distinct().Select(ToMessage).ToList();
        aggregates.ForEach(aggregate => aggregate.ClearDomainEvents());
        context.AddRange(messages);
    }

    private OutboxMessage ToMessage(IDomainEvent domainEvent) => domainEvent switch
    {
        IncidentDeadlinesChanged changed => CreateMessage(
            Queues.IncidentDeadlines, new IncidentDeadlinesMessage(changed.TenantId, changed.IncidentId)),
        _ => throw new InvalidOperationException($"No queue is configured for {domainEvent.GetType().Name}."),
    };

    private OutboxMessage CreateMessage<TPayload>(string queue, TPayload payload) => new()
    {
        Queue = queue,
        Payload = JsonSerializer.Serialize(payload, JsonSerializerOptions.Web),
        CreatedAt = clock.GetUtcNow(),
    };
}
