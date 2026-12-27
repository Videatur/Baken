using System.Net.Http.Json;
using Baken.Contracts;

namespace Baken.Functions;

/// <summary>Calls the automation endpoints of the API.</summary>
public sealed class BakenApiClient(HttpClient http)
{
    public async Task<ReminderState> GetNextReminderAsync(IncidentDeadlinesMessage incident, CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<ReminderState>($"{PathOf(incident)}/next-reminder", cancellationToken)
        ?? throw new InvalidOperationException("The API returned an empty answer.");

    public async Task ReportReminderAsync(IncidentDeadlinesMessage incident, NextReminder reminder, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync(
            $"{PathOf(incident)}/reminders", new ReminderSent(reminder.Stage, reminder.Kind), cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task SaveLedgerDigestAsync(CancellationToken cancellationToken)
    {
        using var response = await http.PostAsync("/automation/ledger-digests", content: null, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static string PathOf(IncidentDeadlinesMessage incident) =>
        $"/automation/tenants/{incident.TenantId}/incidents/{incident.IncidentId}";
}
