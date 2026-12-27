namespace Baken.Domain.Incidents;

public enum MilestoneStatus
{
    /// <summary>The clock hasn't started: it depends on an earlier step.</summary>
    Waiting,
    Open,
    Overdue,
    Submitted,
    SubmittedLate,
}

/// <summary>One legal deadline of an incident.</summary>
/// <param name="ClockStartedAt">Start of the legal window, or null while <paramref name="DueAt"/> is unknown.</param>
/// <param name="DueAt">Null while the deadline depends on something that hasn't happened yet.</param>
public sealed record Milestone(
    ReportStage Stage, DateTimeOffset? ClockStartedAt, DateTimeOffset? DueAt, DateTimeOffset? SubmittedAt)
{
    public MilestoneStatus StatusAt(DateTimeOffset now) => (SubmittedAt, DueAt) switch
    {
        ({ } submitted, { } due) when submitted > due => MilestoneStatus.SubmittedLate,
        ({ }, _) => MilestoneStatus.Submitted,
        (null, null) => MilestoneStatus.Waiting,
        (null, { } due) => now > due ? MilestoneStatus.Overdue : MilestoneStatus.Open,
    };
}
