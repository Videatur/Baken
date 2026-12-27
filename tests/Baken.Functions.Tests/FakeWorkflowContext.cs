using Baken.Contracts;
using Baken.Functions.Reminders;
using Microsoft.DurableTask;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Baken.Functions.Tests;

/// <summary>
/// Plays the part of the Durable Functions runtime for one run of the workflow. The test
/// decides what the API answers and whether the timer or the event comes first.
/// </summary>
internal sealed class FakeWorkflowContext(ReminderState state, bool deadlinesChange = false) : TaskOrchestrationContext
{
    public static readonly IncidentDeadlinesMessage Incident = new(Guid.NewGuid(), Guid.NewGuid());

    public List<ReminderToSend> Sent { get; } = [];
    public DateTime? TimerSetFor { get; private set; }
    public bool TimerWasCancelled { get; private set; }
    public bool StartedOver { get; private set; }

    public override TaskName Name => nameof(ReminderWorkflow);
    public override string InstanceId => "test";
    public override ParentOrchestrationInstance? Parent => null;
    public override DateTime CurrentUtcDateTime => DateTime.UnixEpoch;
    public override bool IsReplaying => false;
    protected override ILoggerFactory LoggerFactory => NullLoggerFactory.Instance;

    public override T GetInput<T>() => (T)(object)Incident;

    public override Task<TResult> CallActivityAsync<TResult>(TaskName name, object? input = null, TaskOptions? options = null)
    {
        if (name.Name == nameof(ReminderActivities.SendReminder))
        {
            Sent.Add((ReminderToSend)input!);
            return Task.FromResult<TResult>(default!);
        }

        return Task.FromResult((TResult)(object)state);
    }

    public override Task CreateTimer(DateTime fireAt, CancellationToken cancellationToken)
    {
        TimerSetFor = fireAt;
        cancellationToken.Register(() => TimerWasCancelled = true);
        return deadlinesChange ? new TaskCompletionSource().Task : Task.CompletedTask;
    }

    public override Task<T> WaitForExternalEvent<T>(string eventName, CancellationToken cancellationToken = default) =>
        deadlinesChange ? Task.FromResult<T>(default!) : new TaskCompletionSource<T>().Task;

    public override void ContinueAsNew(object? newInput = null, bool preserveUnprocessedEvents = true) => StartedOver = true;

    public override void SendEvent(string instanceId, string eventName, object payload) => throw new NotSupportedException();

    public override void SetCustomStatus(object? customStatus) => throw new NotSupportedException();

    public override Task<TResult> CallSubOrchestratorAsync<TResult>(
        TaskName orchestratorName, object? input = null, TaskOptions? options = null) => throw new NotSupportedException();

    public override Guid NewGuid() => throw new NotSupportedException();
}
