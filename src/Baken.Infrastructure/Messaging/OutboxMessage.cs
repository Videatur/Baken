using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Baken.Infrastructure.Messaging;

/// <summary>
/// A message waiting to be put on a queue. It is saved in the same transaction as the change that
/// caused it: a reminder workflow is never started for a change that was rolled back, and never forgotten.
/// </summary>
public sealed class OutboxMessage
{
    private static readonly TimeSpan MaximumDelay = TimeSpan.FromMinutes(10);

    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Queue { get; init; }
    public required string Payload { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? SentAt { get; private set; }
    public int Attempts { get; private set; }
    public DateTimeOffset NextAttemptAt { get; private set; }
    public string? LastError { get; private set; }

    public void MarkSent(DateTimeOffset now) => SentAt = now;

    /// <summary>
    /// Waits longer after every failure (2 s, 4 s, 8 s ... up to 10 minutes) and never gives up:
    /// a lost message could mean a missed legal deadline.
    /// </summary>
    public void RecordFailure(string error, DateTimeOffset now)
    {
        Attempts++;
        LastError = error;
        NextAttemptAt = now + DelayAfter(Attempts);
    }

    private static TimeSpan DelayAfter(int attempts)
    {
        var seconds = Math.Pow(2, Math.Min(attempts, 10));
        return TimeSpan.FromSeconds(Math.Min(seconds, MaximumDelay.TotalSeconds));
    }
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("Outbox");
        builder.Property(message => message.Queue).HasMaxLength(63);

        // Only unsent messages are ever searched, so sent ones stay out of the index.
        builder.HasIndex(message => message.NextAttemptAt).HasFilter("[SentAt] IS NULL");
    }
}
