using System.Globalization;
using Baken.Domain.Common;
using Baken.Domain.Improvements;
using Baken.Domain.Incidents;

namespace Baken.Reporting;

/// <summary>Formats values for the reader of the report: Belgian time and notation, words instead of code names.</summary>
internal static class Labels
{
    private static readonly CultureInfo Belgian = CultureInfo.GetCultureInfo("nl-BE");

    public static string Moment(DateTimeOffset? moment) =>
        moment is { } value ? value.ToBelgianTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : "-";

    public static string Day(DateOnly day) => day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static string Score(decimal score) => score.ToString("0.00", Belgian);

    public static string For(ReportStage stage) => stage switch
    {
        ReportStage.EarlyWarning => "Early warning",
        ReportStage.IncidentNotification => "Incident notification",
        ReportStage.IntermediateReport => "Intermediate report",
        ReportStage.ProgressReport => "Progress report",
        ReportStage.FinalReport => "Final report",
        _ => stage.ToString(),
    };

    public static string For(MilestoneStatus status) => status switch
    {
        MilestoneStatus.Submitted => "On time",
        MilestoneStatus.SubmittedLate => "Late",
        MilestoneStatus.Overdue => "Overdue",
        MilestoneStatus.Open => "Open",
        _ => "Not started",
    };

    public static string For(Significance significance) => significance switch
    {
        Significance.Significant => "Significant",
        Significance.NotSignificant => "Not significant",
        _ => "Not decided yet",
    };

    public static string For(ActionStatus status) => status == ActionStatus.InProgress ? "In progress" : status.ToString();
}
