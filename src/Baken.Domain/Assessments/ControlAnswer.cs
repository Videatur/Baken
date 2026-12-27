using Baken.Domain.Common;

namespace Baken.Domain.Assessments;

/// <summary>
/// The score a company gives itself on one control. Documentation (is it written down and approved?) and
/// implementation (is it really done?) are scored separately, from 1 "Initial" to 5 "Optimizing".
/// </summary>
public sealed class ControlAnswer : Entity
{
    private const int LowestMaturity = 1;
    private const int HighestMaturity = 5;

    public Guid AssessmentId { get; private init; }
    public string ControlCode { get; private init; } = string.Empty;
    public bool IsApplicable { get; private set; }

    /// <summary>Null when the control doesn't apply.</summary>
    public int? Documentation { get; private set; }

    /// <summary>Null when the control doesn't apply.</summary>
    public int? Implementation { get; private set; }

    /// <summary>Explanation for the auditor; required when the control doesn't apply.</summary>
    public string? Notes { get; private set; }

    public string AnsweredBy { get; private set; } = string.Empty;
    public DateTimeOffset AnsweredAt { get; private set; }

    private ControlAnswer()
    {
    }

    internal static ControlAnswer For(Assessment assessment, string controlCode) => new()
    {
        TenantId = assessment.TenantId,
        AssessmentId = assessment.Id,
        ControlCode = controlCode,
    };

    internal void Score(int documentation, int implementation, string? notes)
    {
        EnsureMaturity(documentation);
        EnsureMaturity(implementation);

        IsApplicable = true;
        Documentation = documentation;
        Implementation = implementation;
        Notes = Text.Optional(notes);
    }

    internal void MarkNotApplicable(string? justification)
    {
        Notes = Text.Require(justification, "Explain why this control doesn't apply to your company.");
        IsApplicable = false;
        Documentation = null;
        Implementation = null;
    }

    internal void Sign(string answeredBy, DateTimeOffset now)
    {
        AnsweredBy = answeredBy;
        AnsweredAt = now;
    }

    private static void EnsureMaturity(int level)
    {
        if (level is < LowestMaturity or > HighestMaturity)
        {
            throw new DomainException($"A maturity level goes from {LowestMaturity} to {HighestMaturity}.");
        }
    }
}
