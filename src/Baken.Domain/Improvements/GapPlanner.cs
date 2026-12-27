using Baken.Domain.Assessments;

namespace Baken.Domain.Improvements;

/// <summary>
/// Turns the gaps of an assessment into a first version of the action plan.
/// Key measures come first, because one of them failing means failing the whole level.
/// </summary>
public static class GapPlanner
{
    private const int KeyMeasureDays = 30;
    private const int OtherControlDays = 90;

    /// <summary>One action per control below target that has no unfinished action yet.</summary>
    public static IReadOnlyList<ImprovementAction> Plan(
        Guid tenantId, AssessmentResult result, IReadOnlySet<string> controlsBeingWorkedOn, DateOnly today) =>
        result.Controls
            .Where(gap => gap is { Answer: not null, MeetsTarget: false })
            .Where(gap => !controlsBeingWorkedOn.Contains(gap.Control.Code))
            .OrderByDescending(gap => gap.Control.KeyMeasure)
            .Select(gap => ImprovementAction.Plan(tenantId, gap.Control.Code, gap.Control.Title, owner: null, DueDate(gap, today)))
            .ToList();

    private static DateOnly DueDate(ControlResult gap, DateOnly today) =>
        today.AddDays(gap.Control.KeyMeasure ? KeyMeasureDays : OtherControlDays);
}
