namespace Baken.Contracts;

/// <summary>Answer to the workflow's question "what do I have to do for this incident?".</summary>
/// <param name="IsFinished">The incident is closed, so its deadlines can't change any more.</param>
/// <param name="Next">Null when no reminder is planned at the moment.</param>
public sealed record ReminderState(bool IsFinished, NextReminder? Next);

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
