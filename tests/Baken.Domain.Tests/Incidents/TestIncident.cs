using Baken.Domain.Incidents;

namespace Baken.Domain.Tests.Incidents;

/// <summary>Builds incidents in a given state, so each test only shows what it is about.</summary>
internal static class TestIncident
{
    public static readonly DateTimeOffset Detected = new(2026, 9, 7, 8, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset Aware = Detected.AddHours(2);

    /// <summary>"Now" for tests that don't care: later than everything that happens in them.</summary>
    public static readonly DateTimeOffset MuchLater = Detected.AddYears(1);

    public static Incident Registered() => Incident.Register(
        Guid.NewGuid(),
        "INC-2026-0001",
        new IncidentDetails("Files encrypted", "Shared drive shows .locked files", IncidentCategory.Ransomware, "File server", Detected),
        "An Peeters",
        MuchLater);

    public static Incident Significant(bool isTrustServiceProvider = false)
    {
        var incident = Registered();
        incident.DeclareSignificant(Aware, "Production is down", isTrustServiceProvider, MuchLater);
        return incident;
    }

    public static Incident Notified(DateTimeOffset notifiedAt)
    {
        var incident = Significant();
        incident.Report(ReportStage.EarlyWarning, Aware.AddHours(1));
        incident.Report(ReportStage.IncidentNotification, notifiedAt);
        return incident;
    }

    public static void Report(this Incident incident, ReportStage stage, DateTimeOffset submittedAt) =>
        incident.RecordReport(new ReportSubmission(stage, submittedAt, null, "Text of the report"), "An Peeters", MuchLater);

    public static void ResolveAt(this Incident incident, DateTimeOffset resolvedAt) =>
        incident.Resolve(resolvedAt, "Unpatched VPN appliance", MuchLater);
}
