using Baken.Domain.Incidents;

namespace Baken.Api.Features.Incidents;

public sealed record MilestoneResponse(ReportStage Stage, DateTimeOffset? DueAt, DateTimeOffset? SubmittedAt, MilestoneStatus Status)
{
    public static MilestoneResponse From(Milestone milestone, DateTimeOffset now) =>
        new(milestone.Stage, milestone.DueAt, milestone.SubmittedAt, milestone.StatusAt(now));
}

/// <summary>A line in the list of incidents.</summary>
public sealed record IncidentSummary(
    Guid Id,
    string Reference,
    string Title,
    IncidentCategory Category,
    IncidentStatus Status,
    Significance Significance,
    DateTimeOffset DetectedAt,
    MilestoneResponse? NextDeadline)
{
    public static IncidentSummary From(Incident incident, DateTimeOffset now) => new(
        incident.Id,
        incident.Reference,
        incident.Title,
        incident.Category,
        incident.Status,
        incident.Significance,
        incident.DetectedAt,
        NotificationTimeline.NextDue(incident) is { } milestone ? MilestoneResponse.From(milestone, now) : null);
}

public sealed record ReportResponse(
    ReportStage Stage, DateTimeOffset SubmittedAt, string? AuthorityReference, string Content, string SubmittedBy);

public sealed record NoteResponse(DateTimeOffset WrittenAt, string Author, string Message);

public sealed record ReminderResponse(ReportStage Stage, ReminderKind Kind, DateTimeOffset SentAt);

/// <summary>Everything the incident page shows.</summary>
/// <param name="CriteriaMet">Criteria of the CCB that the impact facts meet: advice for the decision on significance.</param>
public sealed record IncidentDetailsResponse(
    IncidentSummary Summary,
    string Description,
    string AffectedServices,
    string RegisteredBy,
    ImpactFacts Impact,
    IReadOnlyList<SignificanceCriterion> CriteriaMet,
    decimal FinancialLossThresholdEur,
    string? SignificanceRationale,
    DateTimeOffset? AwareAt,
    DateTimeOffset? ResolvedAt,
    string? RootCause,
    IReadOnlyList<MilestoneResponse> Milestones,
    IReadOnlyList<ReportResponse> Reports,
    IReadOnlyList<NoteResponse> Notes,
    IReadOnlyList<ReminderResponse> Reminders)
{
    public static IncidentDetailsResponse From(Incident incident, decimal annualTurnoverEur, DateTimeOffset now) => new(
        IncidentSummary.From(incident, now),
        incident.Description,
        incident.AffectedServices,
        incident.RegisteredBy,
        incident.Impact,
        SignificanceCheck.Evaluate(incident.Impact, annualTurnoverEur),
        SignificanceCheck.FinancialLossThreshold(annualTurnoverEur),
        incident.SignificanceRationale,
        incident.AwareAt,
        incident.ResolvedAt,
        incident.RootCause,
        [.. NotificationTimeline.For(incident).Select(milestone => MilestoneResponse.From(milestone, now))],
        [.. incident.Reports.OrderBy(report => report.SubmittedAt).Select(ToResponse)],
        [.. incident.Notes.OrderByDescending(note => note.WrittenAt).Select(ToResponse)],
        [.. incident.Reminders.OrderBy(reminder => reminder.SentAt).Select(ToResponse)]);

    private static ReportResponse ToResponse(IncidentReport report) =>
        new(report.Stage, report.SubmittedAt, report.AuthorityReference, report.Content, report.SubmittedBy);

    private static NoteResponse ToResponse(IncidentNote note) => new(note.WrittenAt, note.Author, note.Message);

    private static ReminderResponse ToResponse(SentReminder reminder) => new(reminder.Stage, reminder.Kind, reminder.SentAt);
}
