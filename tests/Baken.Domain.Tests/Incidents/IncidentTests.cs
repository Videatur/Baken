using Baken.Domain.Common;
using Baken.Domain.Incidents;
using static Baken.Domain.Tests.Incidents.TestIncident;

namespace Baken.Domain.Tests.Incidents;

public class IncidentTests
{
    [Fact]
    public void Awareness_cannot_come_before_detection() =>
        Should.Throw<DomainException>(() =>
            Registered().DeclareSignificant(Detected.AddMinutes(-1), "Reason", false, MuchLater));

    [Fact]
    public void Reports_follow_the_legal_order()
    {
        var incident = Significant();

        Should.Throw<DomainException>(() => incident.Report(ReportStage.IncidentNotification, Aware.AddHours(1)))
            .Message.ShouldBe("Send the early warning first.");
    }

    [Fact]
    public void An_incident_that_is_not_significant_is_not_reported() =>
        Should.Throw<DomainException>(() => Registered().Report(ReportStage.EarlyWarning, Aware));

    [Fact]
    public void The_early_warning_is_sent_once()
    {
        var incident = Significant();
        incident.Report(ReportStage.EarlyWarning, Aware.AddHours(1));

        Should.Throw<DomainException>(() => incident.Report(ReportStage.EarlyWarning, Aware.AddHours(2)));
    }

    [Fact]
    public void A_final_report_needs_a_resolved_incident() =>
        Should.Throw<DomainException>(() =>
            Notified(Aware.AddHours(5)).Report(ReportStage.FinalReport, Aware.AddHours(6)));

    [Fact]
    public void The_decision_is_final_once_the_csirt_was_informed()
    {
        var incident = Significant();
        incident.Report(ReportStage.EarlyWarning, Aware.AddHours(1));

        Should.Throw<DomainException>(() => incident.DeclareNotSignificant("Changed our mind"));
    }

    [Fact]
    public void A_significant_incident_closes_only_after_the_final_report()
    {
        var incident = Notified(Aware.AddHours(5));
        incident.ResolveAt(Aware.AddHours(6));
        Should.Throw<DomainException>(() => incident.Close(MuchLater));

        incident.Report(ReportStage.FinalReport, Aware.AddHours(7));
        incident.Close(MuchLater);

        incident.Status.ShouldBe(IncidentStatus.Closed);
    }

    [Fact]
    public void An_undecided_incident_cannot_be_closed()
    {
        var incident = Registered();
        incident.ResolveAt(Aware);

        Should.Throw<DomainException>(() => incident.Close(MuchLater));
    }

    [Fact]
    public void Every_change_to_the_deadlines_wakes_the_reminder_workflow()
    {
        var incident = Significant();
        incident.Report(ReportStage.EarlyWarning, Aware.AddHours(1));

        incident.DomainEvents.OfType<IncidentDeadlinesChanged>().Count().ShouldBe(2);
    }
}
