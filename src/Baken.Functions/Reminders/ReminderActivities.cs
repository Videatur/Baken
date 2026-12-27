using Baken.Contracts;
using Baken.Functions.Email;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;

namespace Baken.Functions.Reminders;

public sealed record ReminderToSend(IncidentDeadlinesMessage Incident, NextReminder Reminder);

/// <summary>The steps of the workflow that talk to the outside world. Durable Functions retries them when they fail.</summary>
public sealed class ReminderActivities(BakenApiClient api, IEmailSender email, IConfiguration configuration)
{
    [Function(nameof(AskNextReminder))]
    public Task<ReminderState> AskNextReminder([ActivityTrigger] IncidentDeadlinesMessage incident, CancellationToken cancellationToken) =>
        api.GetNextReminderAsync(incident, cancellationToken);

    /// <summary>
    /// Sends the e-mail and then reports it to the API. If reporting fails the e-mail is sent again
    /// on the next attempt: one reminder too many is better than one too few.
    /// </summary>
    [Function(nameof(SendReminder))]
    public async Task SendReminder([ActivityTrigger] ReminderToSend toSend, CancellationToken cancellationToken)
    {
        var message = ReminderEmail.Write(toSend.Reminder, LinkTo(toSend.Incident));
        await email.SendAsync(toSend.Reminder.Recipient, message, cancellationToken);
        await api.ReportReminderAsync(toSend.Incident, toSend.Reminder, cancellationToken);
    }

    private string LinkTo(IncidentDeadlinesMessage incident) =>
        $"{configuration["Web:BaseAddress"]?.TrimEnd('/')}/incidents/{incident.IncidentId}";
}
