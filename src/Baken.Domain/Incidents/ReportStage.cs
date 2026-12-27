namespace Baken.Domain.Incidents;

/// <summary>The reports a company owes the national CSIRT, in the order of article 35 of the NIS2 law.</summary>
public enum ReportStage
{
    /// <summary>First alert: is it malicious, and may it cross borders?</summary>
    EarlyWarning,

    /// <summary>Initial assessment of severity and impact, with indicators of compromise if there are any.</summary>
    IncidentNotification,

    /// <summary>Only when the CSIRT or the sector authority asks for an update, so it has no deadline of its own.</summary>
    IntermediateReport,

    /// <summary>Replaces the final report for as long as the incident is still going on.</summary>
    ProgressReport,

    /// <summary>Root cause, impact and measures taken.</summary>
    FinalReport,
}
