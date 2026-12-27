using Baken.Domain.Assessments;
using Baken.Domain.Improvements;
using Baken.Domain.Incidents;
using Baken.Domain.Organisations;
using Baken.Domain.Suppliers;

namespace Baken.Reporting;

/// <summary>Everything the audit report shows, already loaded. The report itself never touches the database.</summary>
public sealed record AuditReport(
    Organisation Organisation,
    DateTimeOffset GeneratedAt,
    string GeneratedBy,
    AssessmentSection? Assessment,
    IReadOnlyList<ImprovementAction> Actions,
    IReadOnlyList<Incident> Incidents,
    IReadOnlyList<SupplierLine> Suppliers,
    LedgerLine Ledger);

public sealed record AssessmentSection(
    string Framework, decimal Target, DateTimeOffset? CompletedAt, AssessmentResult Result, IReadOnlyDictionary<string, int> EvidenceCountByControl);

public sealed record SupplierLine(string Name, string Service, Criticality Criticality, int? Score, RiskLevel Risk);

/// <summary>Outcome of the integrity check on the audit trail, done while the report was made.</summary>
public sealed record LedgerLine(bool IsIntact, int DigestsChecked, DateTimeOffset? LatestDigestAt);
