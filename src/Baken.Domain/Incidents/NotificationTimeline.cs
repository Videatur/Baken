using Baken.Domain.Common;

namespace Baken.Domain.Incidents;

/// <summary>
/// Works out the legal deadlines of a significant incident (article 35 of the Belgian NIS2 law):
/// <list type="bullet">
///   <item>early warning within 24 hours of becoming aware of the incident;</item>
///   <item>incident notification within 72 hours, or 24 hours for trust service providers;</item>
///   <item>final report within one month of that notification;</item>
///   <item>if the incident is still going on by then, a progress report instead,
///   followed by the final report within one month of handling the incident.</item>
/// </list>
/// </summary>
public static class NotificationTimeline
{
    private static readonly TimeSpan EarlyWarningWindow = TimeSpan.FromHours(24);
    private static readonly TimeSpan NotificationWindow = TimeSpan.FromHours(72);
    private static readonly TimeSpan TrustServiceNotificationWindow = TimeSpan.FromHours(24);

    /// <summary>All milestones of the incident in order; empty when it isn't significant.</summary>
    public static IReadOnlyList<Milestone> For(Incident incident)
    {
        if (incident.AwareAt is not { } awareAt)
        {
            return [];
        }

        var notification = Notification(incident, awareAt);
        var closingReportDueAt = notification.SubmittedAt?.AddBelgianMonth();

        List<Milestone> milestones = [EarlyWarning(incident, awareAt), notification];
        if (NeedsProgressReport(incident))
        {
            milestones.Add(new Milestone(
                ReportStage.ProgressReport, notification.SubmittedAt, closingReportDueAt,
                incident.SubmissionOf(ReportStage.ProgressReport)));
        }

        milestones.Add(FinalReport(incident, notification.SubmittedAt, closingReportDueAt));
        return milestones;
    }

    /// <summary>The report to send next, or null when nothing is owed right now.</summary>
    public static Milestone? NextDue(Incident incident) =>
        For(incident).FirstOrDefault(milestone => milestone is { SubmittedAt: null, DueAt: not null });

    private static Milestone EarlyWarning(Incident incident, DateTimeOffset awareAt) => new(
        ReportStage.EarlyWarning, awareAt, awareAt + EarlyWarningWindow, incident.SubmissionOf(ReportStage.EarlyWarning));

    private static Milestone Notification(Incident incident, DateTimeOffset awareAt)
    {
        var window = incident.HasTrustServiceDeadlines ? TrustServiceNotificationWindow : NotificationWindow;
        return new Milestone(
            ReportStage.IncidentNotification, awareAt, awareAt + window, incident.SubmissionOf(ReportStage.IncidentNotification));
    }

    /// <summary>
    /// A progress report is owed once the notification is in and the incident is still going on.
    /// One that was sent stays on the timeline after the incident is resolved.
    /// </summary>
    private static bool NeedsProgressReport(Incident incident) =>
        incident.SubmissionOf(ReportStage.ProgressReport) is not null
        || (incident.SubmissionOf(ReportStage.IncidentNotification) is not null && incident.ResolvedAt is null);

    private static Milestone FinalReport(Incident incident, DateTimeOffset? notifiedAt, DateTimeOffset? regularDueAt)
    {
        var submittedAt = incident.SubmissionOf(ReportStage.FinalReport);
        if (incident.ResolvedAt is not { } resolvedAt)
        {
            return new Milestone(ReportStage.FinalReport, null, null, submittedAt);
        }

        // Only an incident that outlived the regular deadline, and was covered by a progress report, gets the extra month.
        var isExtended = resolvedAt > regularDueAt && incident.SubmissionOf(ReportStage.ProgressReport) is not null;
        return isExtended
            ? new Milestone(ReportStage.FinalReport, resolvedAt, resolvedAt.AddBelgianMonth(), submittedAt)
            : new Milestone(ReportStage.FinalReport, notifiedAt, regularDueAt, submittedAt);
    }
}
