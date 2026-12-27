namespace Baken.Domain.Incidents;

/// <summary>The moments at which the security contact is reminded of a deadline.</summary>
public enum ReminderKind
{
    /// <summary>The clock has just started.</summary>
    Started,
    Halfway,

    /// <summary>Most of the time is gone: about 3.5 hours are left of a 24-hour window.</summary>
    Urgent,
    Overdue,
}

public sealed record PlannedReminder(ReportStage Stage, ReminderKind Kind, DateTimeOffset SendAt, DateTimeOffset DueAt);

/// <summary>
/// Spreads the reminders over a legal window. They are fractions of the window rather than fixed hours,
/// so the same plan fits a 24-hour early warning and a one-month final report.
/// </summary>
public static class ReminderPlan
{
    private static readonly (ReminderKind Kind, double Fraction)[] Schedule =
    [
        (ReminderKind.Started, 0),
        (ReminderKind.Halfway, 0.5),
        (ReminderKind.Urgent, 0.85),
        (ReminderKind.Overdue, 1),
    ];

    /// <summary>
    /// The next reminder to send for <paramref name="milestone"/>. When several moments have already passed, for
    /// example because the incident was registered late, only the most recent one is sent. Null when all are done.
    /// </summary>
    public static PlannedReminder? Next(Milestone milestone, IReadOnlyCollection<ReminderKind> alreadySent, DateTimeOffset now)
    {
        if (milestone is not { ClockStartedAt: { } startedAt, DueAt: { } dueAt })
        {
            return null;
        }

        var reminders = Schedule
            .Select(step => new PlannedReminder(milestone.Stage, step.Kind, startedAt + (dueAt - startedAt) * step.Fraction, dueAt))
            .ToList();

        var latestPassed = reminders.LastOrDefault(reminder => reminder.SendAt <= now);
        return latestPassed is not null && !alreadySent.Contains(latestPassed.Kind)
            ? latestPassed
            : reminders.FirstOrDefault(reminder => reminder.SendAt > now);
    }
}
