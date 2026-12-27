namespace Baken.Contracts;

/// <summary>The next reminder of an incident, with everything needed to write the e-mail.</summary>
/// <param name="Stage">Report that is owed: EarlyWarning, IncidentNotification, ProgressReport or FinalReport.</param>
/// <param name="Kind">Started, Halfway, Urgent or Overdue.</param>
/// <param name="Language">Dutch, French or English.</param>
public sealed record NextReminder(
    string Stage,
    string Kind,
    DateTimeOffset SendAt,
    DateTimeOffset DueAt,
    string IncidentReference,
    string IncidentTitle,
    string Recipient,
    string Language);

/// <summary>Tells the API that a reminder went out.</summary>
public sealed record ReminderSent(string Stage, string Kind);
