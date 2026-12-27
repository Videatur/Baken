using Azure;
using Azure.Storage.Queues;
using Baken.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Baken.Infrastructure.Messaging;

/// <summary>
/// Moves outbox messages to the storage queues, oldest first. A message can be sent twice if the
/// process stops at the wrong moment, or if two instances run; the reminder workflow doesn't mind.
/// </summary>
public sealed partial class OutboxDispatcher(
    IServiceScopeFactory scopeFactory, QueueServiceClient queues, TimeProvider clock, ILogger<OutboxDispatcher> logger)
    : BackgroundService
{
    private const int BatchSize = 50;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval, clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await DispatchSafelyAsync(stoppingToken);
        }
    }

    /// <summary>An exception that escapes a hosted service stops the whole API, so a database hiccup is logged and tried again.</summary>
    private async Task DispatchSafelyAsync(CancellationToken stoppingToken)
    {
        try
        {
            await DispatchPendingAsync(stoppingToken);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            LogDispatchFailed(exception);
        }
    }

    private async Task DispatchPendingAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BakenDbContext>();

        foreach (var message in await LoadPendingAsync(db, cancellationToken))
        {
            await SendAsync(message, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private Task<List<OutboxMessage>> LoadPendingAsync(BakenDbContext db, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return db.Outbox
            .Where(message => message.SentAt == null && message.NextAttemptAt <= now)
            .OrderBy(message => message.CreatedAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);
    }

    private async Task SendAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        try
        {
            await queues.GetQueueClient(message.Queue).SendMessageAsync(message.Payload, cancellationToken);
            message.MarkSent(clock.GetUtcNow());
        }
        catch (RequestFailedException exception)
        {
            message.RecordFailure(exception.Message, clock.GetUtcNow());
            LogSendFailed(message.Id, message.Queue, message.Attempts, exception);
        }
    }

    [LoggerMessage(LogLevel.Error, "Outbox dispatch round failed")]
    private partial void LogDispatchFailed(Exception exception);

    [LoggerMessage(LogLevel.Warning, "Could not send outbox message {MessageId} to {Queue} (attempt {Attempt})")]
    private partial void LogSendFailed(Guid messageId, string queue, int attempt, Exception exception);
}
