using Baken.Domain.Incidents;
using static Baken.Domain.Tests.Incidents.TestIncident;

namespace Baken.Domain.Tests.Incidents;

public class ReminderPlanTests
{
    private static readonly Milestone EarlyWarning = new(ReportStage.EarlyWarning, Aware, Aware.AddHours(24), null);

    [Fact]
    public void The_first_reminder_goes_out_as_soon_as_the_clock_starts() =>
        Next([], Aware).ShouldBe((ReminderKind.Started, Aware));

    [Fact]
    public void The_next_reminder_is_halfway_the_window() =>
        Next([ReminderKind.Started], Aware.AddMinutes(1)).ShouldBe((ReminderKind.Halfway, Aware.AddHours(12)));

    [Fact]
    public void Missed_reminders_are_skipped_in_favour_of_the_latest() =>
        Next([], Aware.AddHours(21)).ShouldBe((ReminderKind.Urgent, Aware.AddMinutes(1224)));

    [Fact]
    public void Nothing_follows_the_overdue_reminder() =>
        ReminderPlan.Next(EarlyWarning, [ReminderKind.Overdue], Aware.AddHours(30)).ShouldBeNull();

    [Fact]
    public void An_incident_moves_on_to_the_next_stage_once_a_report_is_sent()
    {
        var incident = Significant();
        incident.RecordReminder(ReportStage.EarlyWarning, ReminderKind.Started, Aware);
        incident.Report(ReportStage.EarlyWarning, Aware.AddHours(1));

        var reminder = incident.NextReminder(Aware.AddHours(1)).ShouldNotBeNull();

        reminder.Stage.ShouldBe(ReportStage.IncidentNotification);
        reminder.Kind.ShouldBe(ReminderKind.Started);
    }

    [Fact]
    public void Recording_a_reminder_twice_keeps_one()
    {
        var incident = Significant();

        incident.RecordReminder(ReportStage.EarlyWarning, ReminderKind.Started, Aware);
        incident.RecordReminder(ReportStage.EarlyWarning, ReminderKind.Started, Aware.AddMinutes(1));

        incident.Reminders.Count.ShouldBe(1);
    }

    private static (ReminderKind, DateTimeOffset) Next(ReminderKind[] sent, DateTimeOffset now)
    {
        var reminder = ReminderPlan.Next(EarlyWarning, sent, now).ShouldNotBeNull();
        return (reminder.Kind, reminder.SendAt);
    }
}
