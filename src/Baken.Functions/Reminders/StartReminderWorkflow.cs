using Baken.Contracts;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.DurableTask.Client;

namespace Baken.Functions.Reminders;

/// <summary>
/// Makes sure that an incident whose deadlines changed has a workflow, and that the workflow knows about the change.
/// There is one workflow per incident, recognisable by its id, so a repeated message doesn't cause double e-mails.
/// </summary>
public static class StartReminderWorkflow
{
    [Function(nameof(StartReminderWorkflow))]
    public static async Task Run(
        [QueueTrigger(Queues.IncidentDeadlines, Connection = "Storage")] IncidentDeadlinesMessage message,
        [DurableClient] DurableTaskClient workflows,
        CancellationToken cancellationToken)
    {
        var instanceId = $"incident-{message.IncidentId}";
        var instance = await workflows.GetInstanceAsync(instanceId, cancellationToken);

        if (instance is null or { IsCompleted: true })
        {
            await workflows.ScheduleNewOrchestrationInstanceAsync(
                nameof(ReminderWorkflow), message, new StartOrchestrationOptions(instanceId), cancellationToken);
        }
        else
        {
            await workflows.RaiseEventAsync(instanceId, ReminderWorkflow.DeadlinesChanged, cancellation: cancellationToken);
        }
    }
}
