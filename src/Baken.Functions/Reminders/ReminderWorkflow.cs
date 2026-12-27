using Baken.Contracts;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace Baken.Functions.Reminders;

/// <summary>
/// Guards the legal deadlines of one incident for as long as it is open, which can be months. It asks the API for the next
/// reminder, sleeps until that moment and sends it. When the deadlines change in the meantime it wakes up and asks again.
/// </summary>
/// <remarks>
/// While it sleeps nothing runs and nothing is paid: Durable Functions stores the timer and starts the workflow
/// again when it goes off, also after a restart or a new deployment.
/// </remarks>
public static class ReminderWorkflow
{
    /// <summary>Name of the event raised when a report was sent, the incident was resolved, and so on.</summary>
    public const string DeadlinesChanged = nameof(DeadlinesChanged);

    /// <summary>
    /// Keeps trying for more than half a day when the API or the mail server is down,
    /// waiting from ten seconds up to ten minutes between attempts.
    /// </summary>
    private static readonly TaskOptions KeepTrying = TaskOptions.FromRetryPolicy(new RetryPolicy(
        maxNumberOfAttempts: 100,
        firstRetryInterval: TimeSpan.FromSeconds(10),
        backoffCoefficient: 2,
        maxRetryInterval: TimeSpan.FromMinutes(10)));

    [Function(nameof(ReminderWorkflow))]
    public static async Task Run([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var incident = context.GetInput<IncidentDeadlinesMessage>()
            ?? throw new InvalidOperationException("The workflow was started without an incident.");

        var state = await context.CallActivityAsync<ReminderState>(nameof(ReminderActivities.AskNextReminder), incident, KeepTrying);
        if (state.IsFinished)
        {
            return;
        }

        if (await SleepUntilAsync(context, state.Next?.SendAt))
        {
            await context.CallActivityAsync(
                nameof(ReminderActivities.SendReminder), new ReminderToSend(incident, state.Next!), KeepTrying);
        }

        // Start over with an empty history instead of looping, which would make the history grow without end.
        // Events that arrived in the meantime are kept, so no change is missed.
        context.ContinueAsNew(incident, preserveUnprocessedEvents: true);
    }

    /// <summary>
    /// Returns true when the moment has come, false when the deadlines changed first.
    /// Without a moment it only waits for a change.
    /// </summary>
    private static async Task<bool> SleepUntilAsync(TaskOrchestrationContext context, DateTimeOffset? moment)
    {
        var changed = context.WaitForExternalEvent<object?>(DeadlinesChanged);
        if (moment is null)
        {
            await changed;
            return false;
        }

        using var cancelTimer = new CancellationTokenSource();
        var timer = context.CreateTimer(moment.Value.UtcDateTime, cancelTimer.Token);
        var winner = await Task.WhenAny(timer, changed);

        // A timer that is still running would keep the workflow from finishing. Not CancelAsync: it continues on
        // another thread, and a workflow has to run on the one thread that can replay it step by step.
        cancelTimer.Cancel();
        return winner == timer;
    }
}
