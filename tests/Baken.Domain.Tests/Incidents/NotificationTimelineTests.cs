using Baken.Domain.Incidents;
using static Baken.Domain.Tests.Incidents.TestIncident;

namespace Baken.Domain.Tests.Incidents;

public class NotificationTimelineTests
{
    private static readonly DateTimeOffset NotifiedAt = Aware.AddHours(48);
    private static readonly DateTimeOffset OneMonthAfterNotification = new(2026, 10, 9, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void An_incident_that_is_not_significant_has_no_deadlines()
    {
        var incident = Registered();
        incident.DeclareNotSignificant("Blocked by the mail filter");

        NotificationTimeline.For(incident).ShouldBeEmpty();
        NotificationTimeline.NextDue(incident).ShouldBeNull();
    }

    [Fact]
    public void The_clock_starts_at_awareness_and_not_at_detection()
    {
        var milestones = NotificationTimeline.For(Significant());

        milestones.Select(m => (m.Stage, m.DueAt)).ShouldBe(
        [
            (ReportStage.EarlyWarning, Aware.AddHours(24)),
            (ReportStage.IncidentNotification, Aware.AddHours(72)),
            (ReportStage.FinalReport, null),
        ]);
    }

    [Fact]
    public void Trust_service_providers_notify_within_24_hours() =>
        DueAt(Significant(isTrustServiceProvider: true), ReportStage.IncidentNotification).ShouldBe(Aware.AddHours(24));

    [Fact]
    public void The_final_report_is_due_a_month_after_the_actual_notification()
    {
        var incident = Notified(NotifiedAt);
        incident.ResolveAt(NotifiedAt.AddDays(3));

        var next = NotificationTimeline.NextDue(incident).ShouldNotBeNull();

        next.Stage.ShouldBe(ReportStage.FinalReport);
        next.DueAt.ShouldBe(OneMonthAfterNotification);
    }

    [Fact]
    public void An_ongoing_incident_owes_a_progress_report_instead()
    {
        var next = NotificationTimeline.NextDue(Notified(NotifiedAt)).ShouldNotBeNull();

        next.Stage.ShouldBe(ReportStage.ProgressReport);
        next.DueAt.ShouldBe(OneMonthAfterNotification);
    }

    [Fact]
    public void After_a_progress_report_the_final_report_waits_for_the_incident_to_be_resolved()
    {
        var incident = Notified(NotifiedAt);
        incident.Report(ReportStage.ProgressReport, OneMonthAfterNotification.AddDays(-1));
        NotificationTimeline.NextDue(incident).ShouldBeNull();

        incident.ResolveAt(new DateTimeOffset(2026, 10, 20, 9, 0, 0, TimeSpan.Zero));

        // One month later the clocks have gone back, so 11:00 in Brussels is 10:00 UTC.
        DueAt(incident, ReportStage.FinalReport).ShouldBe(new DateTimeOffset(2026, 11, 20, 10, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void An_early_progress_report_does_not_extend_the_regular_deadline()
    {
        var incident = Notified(NotifiedAt);
        incident.Report(ReportStage.ProgressReport, NotifiedAt.AddDays(2));
        incident.ResolveAt(NotifiedAt.AddDays(5));

        DueAt(incident, ReportStage.FinalReport).ShouldBe(OneMonthAfterNotification);
    }

    [Fact]
    public void Status_tells_open_overdue_and_late_reports_apart()
    {
        var due = Aware.AddHours(24);
        var open = new Milestone(ReportStage.EarlyWarning, Aware, due, null);

        open.StatusAt(due).ShouldBe(MilestoneStatus.Open);
        open.StatusAt(due.AddSeconds(1)).ShouldBe(MilestoneStatus.Overdue);
        (open with { SubmittedAt = due }).StatusAt(MuchLater).ShouldBe(MilestoneStatus.Submitted);
        (open with { SubmittedAt = due.AddMinutes(1) }).StatusAt(MuchLater).ShouldBe(MilestoneStatus.SubmittedLate);
        (open with { DueAt = null }).StatusAt(MuchLater).ShouldBe(MilestoneStatus.Waiting);
    }

    private static DateTimeOffset? DueAt(Incident incident, ReportStage stage) =>
        NotificationTimeline.For(incident).Single(milestone => milestone.Stage == stage).DueAt;
}
