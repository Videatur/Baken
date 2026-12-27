using Baken.Domain.Common;

namespace Baken.Domain.Incidents;

/// <summary>A report as it was sent to the CSIRT. It is never edited: a correction goes in the next report.</summary>
public sealed class IncidentReport : Entity
{
    public Guid IncidentId { get; private init; }
    public ReportStage Stage { get; private init; }
    public DateTimeOffset SubmittedAt { get; private init; }

    /// <summary>Case number given by the CSIRT, if it gave one.</summary>
    public string? AuthorityReference { get; private init; }

    public string Content { get; private init; } = string.Empty;
    public string SubmittedBy { get; private init; } = string.Empty;

    private IncidentReport()
    {
    }

    internal static IncidentReport Create(Incident incident, ReportSubmission submission, string submittedBy) => new()
    {
        TenantId = incident.TenantId,
        IncidentId = incident.Id,
        Stage = submission.Stage,
        SubmittedAt = submission.SubmittedAt,
        AuthorityReference = Text.Optional(submission.AuthorityReference),
        Content = Text.Require(submission.Content, "Paste the text that was sent to the CSIRT."),
        SubmittedBy = submittedBy,
    };
}

/// <summary>What the user fills in after sending a report through the CCB's portal.</summary>
public sealed record ReportSubmission(ReportStage Stage, DateTimeOffset SubmittedAt, string? AuthorityReference, string Content);

/// <summary>An entry in the incident's logbook: what was found or done, by whom and when.</summary>
public sealed class IncidentNote : Entity
{
    public Guid IncidentId { get; private init; }
    public DateTimeOffset WrittenAt { get; private init; }
    public string Author { get; private init; } = string.Empty;
    public string Message { get; private init; } = string.Empty;

    private IncidentNote()
    {
    }

    internal static IncidentNote Create(Incident incident, string message, string author, DateTimeOffset now) => new()
    {
        TenantId = incident.TenantId,
        IncidentId = incident.Id,
        WrittenAt = now,
        Author = author,
        Message = Text.Require(message, "Write a note first."),
    };
}

/// <summary>Proof that a reminder went out; it also keeps the workflow from sending the same one twice.</summary>
public sealed class SentReminder : Entity
{
    public Guid IncidentId { get; private init; }
    public ReportStage Stage { get; private init; }
    public ReminderKind Kind { get; private init; }
    public DateTimeOffset SentAt { get; private init; }

    private SentReminder()
    {
    }

    internal static SentReminder Create(Incident incident, ReportStage stage, ReminderKind kind, DateTimeOffset now) => new()
    {
        TenantId = incident.TenantId,
        IncidentId = incident.Id,
        Stage = stage,
        Kind = kind,
        SentAt = now,
    };
}
