using Baken.Domain.Common;

namespace Baken.Domain.Incidents;

public enum IncidentCategory
{
    Ransomware,
    Phishing,
    AccountCompromise,
    DataBreach,
    DenialOfService,
    SupplierOutage,
    SystemFailure,
    Other,
}

public enum IncidentStatus
{
    Investigating,
    Resolved,
    Closed,
}

/// <summary>Outcome of the question "do we have to notify this?".</summary>
public enum Significance
{
    Undecided,
    NotSignificant,
    Significant,
}

/// <summary>
/// A cyber incident, from detection to the final report. Declaring it significant starts the legal
/// clock; the deadlines themselves are worked out by <see cref="NotificationTimeline"/>.
/// </summary>
public sealed class Incident : AggregateRoot
{
    private readonly List<IncidentReport> _reports = [];
    private readonly List<IncidentNote> _notes = [];
    private readonly List<SentReminder> _reminders = [];

    /// <summary>Number people use in conversation, for example INC-2026-0007.</summary>
    public string Reference { get; private init; } = string.Empty;

    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public IncidentCategory Category { get; private set; }
    public string AffectedServices { get; private set; } = string.Empty;
    public DateTimeOffset DetectedAt { get; private init; }
    public string RegisteredBy { get; private init; } = string.Empty;
    public IncidentStatus Status { get; private set; }
    public ImpactFacts Impact { get; private set; } = ImpactFacts.Unknown;

    public Significance Significance { get; private set; }

    /// <summary>Why the incident is, or isn't, considered significant. An auditor will ask.</summary>
    public string? SignificanceRationale { get; private set; }

    /// <summary>
    /// When the company had reasonable certainty that the incident is significant. This starts
    /// the legal clock and is usually later than <see cref="DetectedAt"/>.
    /// </summary>
    public DateTimeOffset? AwareAt { get; private set; }

    /// <summary>Copied from the organisation when the clock starts, so a later profile change doesn't move past deadlines.</summary>
    public bool HasTrustServiceDeadlines { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }
    public string? RootCause { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }

    public IReadOnlyList<IncidentReport> Reports => _reports;
    public IReadOnlyList<IncidentNote> Notes => _notes;
    public IReadOnlyList<SentReminder> Reminders => _reminders;

    private Incident()
    {
    }

    public static Incident Register(
        Guid tenantId, string reference, IncidentDetails details, string registeredBy, DateTimeOffset now)
    {
        EnsureNotInFuture(details.DetectedAt, now, "An incident can't be detected in the future.");

        return new Incident
        {
            TenantId = tenantId,
            Reference = reference,
            Title = Text.Require(details.Title, "Give the incident a title."),
            Description = Text.Require(details.Description, "Describe what was noticed."),
            AffectedServices = Text.Require(details.AffectedServices, "Say which services or systems are affected."),
            Category = details.Category,
            DetectedAt = details.DetectedAt.ToUniversalTime(),
            RegisteredBy = registeredBy,
        };
    }

    public void UpdateImpact(ImpactFacts impact)
    {
        EnsureNotClosed();
        impact.EnsureValid();
        Impact = impact;
    }

    /// <summary>Starts the legal clock at <paramref name="awareAt"/>. Can be repeated to correct that moment until the first report is sent.</summary>
    public void DeclareSignificant(DateTimeOffset awareAt, string rationale, bool isTrustServiceProvider, DateTimeOffset now)
    {
        EnsureNotClosed();
        EnsureNothingReported();
        EnsureNotInFuture(awareAt, now, "The moment of awareness can't be in the future.");
        if (awareAt < DetectedAt)
        {
            throw new DomainException("You can't be aware of an incident before it was detected.");
        }

        SignificanceRationale = Text.Require(rationale, "Explain why the incident is significant.");
        Significance = Significance.Significant;
        AwareAt = awareAt.ToUniversalTime();
        HasTrustServiceDeadlines = isTrustServiceProvider;
        RaiseDeadlinesChanged();
    }

    public void DeclareNotSignificant(string rationale)
    {
        EnsureNotClosed();
        EnsureNothingReported();

        SignificanceRationale = Text.Require(rationale, "Explain why the incident is not significant.");
        Significance = Significance.NotSignificant;
        AwareAt = null;
        RaiseDeadlinesChanged();
    }

    /// <summary>Records a report that was sent to the CSIRT, in the order the law prescribes.</summary>
    public void RecordReport(ReportSubmission submission, string submittedBy, DateTimeOffset now)
    {
        EnsureNotClosed();
        EnsureNotInFuture(submission.SubmittedAt, now, "A report can't be sent in the future.");
        EnsureStageAllowed(submission.Stage);
        if (submission.SubmittedAt < LastReportAt())
        {
            throw new DomainException("This report can't have been sent before the previous one.");
        }

        _reports.Add(IncidentReport.Create(this, submission with { SubmittedAt = submission.SubmittedAt.ToUniversalTime() }, submittedBy));
        RaiseDeadlinesChanged();
    }

    public void AddNote(string message, string author, DateTimeOffset now) =>
        _notes.Add(IncidentNote.Create(this, message, author, now));

    public void Resolve(DateTimeOffset resolvedAt, string rootCause, DateTimeOffset now)
    {
        if (Status != IncidentStatus.Investigating)
        {
            throw new DomainException("This incident is already resolved.");
        }

        EnsureNotInFuture(resolvedAt, now, "An incident can't be resolved in the future.");
        if (resolvedAt < DetectedAt)
        {
            throw new DomainException("An incident can't be resolved before it was detected.");
        }

        RootCause = Text.Require(rootCause, "Describe the root cause.");
        ResolvedAt = resolvedAt.ToUniversalTime();
        Status = IncidentStatus.Resolved;
        RaiseDeadlinesChanged();
    }

    /// <summary>Archives the incident. Refused while the authorities are still waiting for something.</summary>
    public void Close(DateTimeOffset now)
    {
        if (Status != IncidentStatus.Resolved)
        {
            throw new DomainException("Resolve the incident before closing it.");
        }

        if (Significance == Significance.Undecided)
        {
            throw new DomainException("Decide whether the incident is significant before closing it.");
        }

        if (Significance == Significance.Significant && SubmissionOf(ReportStage.FinalReport) is null)
        {
            throw new DomainException("The final report hasn't been sent to the CSIRT yet.");
        }

        Status = IncidentStatus.Closed;
        ClosedAt = now;
        RaiseDeadlinesChanged();
    }

    /// <summary>When the first report of <paramref name="stage"/> was sent, or null.</summary>
    public DateTimeOffset? SubmissionOf(ReportStage stage) =>
        _reports.Where(report => report.Stage == stage).Min(report => (DateTimeOffset?)report.SubmittedAt);

    /// <summary>The reminder that is due now or next, or null when there is nothing left to remind of.</summary>
    public PlannedReminder? NextReminder(DateTimeOffset now)
    {
        if (NotificationTimeline.NextDue(this) is not { } milestone)
        {
            return null;
        }

        var alreadySent = _reminders.Where(reminder => reminder.Stage == milestone.Stage).Select(reminder => reminder.Kind).ToList();
        return ReminderPlan.Next(milestone, alreadySent, now);
    }

    /// <summary>Recording the same reminder twice does nothing, because the workflow may retry.</summary>
    public void RecordReminder(ReportStage stage, ReminderKind kind, DateTimeOffset now)
    {
        if (!_reminders.Any(reminder => reminder.Stage == stage && reminder.Kind == kind))
        {
            _reminders.Add(SentReminder.Create(this, stage, kind, now));
        }
    }

    private void EnsureStageAllowed(ReportStage stage)
    {
        if (Significance != Significance.Significant)
        {
            throw new DomainException("Only a significant incident is reported to the CSIRT.");
        }

        // The other two stages may be repeated, for example one progress report a month.
        var isOnlySentOnce = stage is ReportStage.EarlyWarning or ReportStage.IncidentNotification or ReportStage.FinalReport;
        if (isOnlySentOnce && SubmissionOf(stage) is not null)
        {
            throw new DomainException("This report was already sent.");
        }

        if (MissingBefore(stage) is { } problem)
        {
            throw new DomainException(problem);
        }
    }

    /// <summary>What still has to happen before a report of this stage makes sense, or null when it can go out.</summary>
    private string? MissingBefore(ReportStage stage) => stage switch
    {
        ReportStage.IncidentNotification or ReportStage.IntermediateReport when SubmissionOf(ReportStage.EarlyWarning) is null =>
            "Send the early warning first.",
        ReportStage.ProgressReport or ReportStage.FinalReport when SubmissionOf(ReportStage.IncidentNotification) is null =>
            "Send the incident notification first.",
        ReportStage.ProgressReport when ResolvedAt is not null =>
            "The incident is resolved: send the final report instead of a progress report.",
        ReportStage.FinalReport when ResolvedAt is null =>
            "The incident is still going on: send a progress report, or resolve the incident first.",
        _ => null,
    };

    private DateTimeOffset? LastReportAt() => _reports.Max(report => (DateTimeOffset?)report.SubmittedAt) ?? AwareAt;

    private void EnsureNotClosed()
    {
        if (Status == IncidentStatus.Closed)
        {
            throw new DomainException("This incident is closed.");
        }
    }

    private void EnsureNothingReported()
    {
        if (_reports.Count > 0)
        {
            throw new DomainException("The CSIRT was already informed, so this decision can't be changed any more.");
        }
    }

    private static void EnsureNotInFuture(DateTimeOffset moment, DateTimeOffset now, string message)
    {
        if (moment > now)
        {
            throw new DomainException(message);
        }
    }

    private void RaiseDeadlinesChanged() => Raise(new IncidentDeadlinesChanged(TenantId, Id));
}

/// <summary>What is known at the moment an incident is registered.</summary>
public sealed record IncidentDetails(
    string Title, string Description, IncidentCategory Category, string AffectedServices, DateTimeOffset DetectedAt);

/// <summary>The next deadline may have moved, appeared or disappeared: the reminder workflow has to look again.</summary>
public sealed record IncidentDeadlinesChanged(Guid TenantId, Guid IncidentId) : IDomainEvent;
