namespace Baken.Domain.Assessments;

public sealed record ControlResult(CyFunControl Control, ControlAnswer? Answer, MaturityScore Score, bool MeetsTarget);

public sealed record CategoryResult(CyFunCategory Category, MaturityScore Score, IReadOnlyList<ControlResult> Controls);

/// <summary>
/// Scores an assessment the way the CCB's self-assessment workbook does: controls are averaged per subcategory,
/// subcategories per category, and the total is the average of the categories. A category with one control
/// therefore weighs as much as one with eight, which a flat average over all controls would get wrong.
/// </summary>
public sealed record AssessmentResult(decimal Total, int AnsweredCount, int ControlCount, IReadOnlyList<CategoryResult> Categories, bool Passes)
{
    /// <summary>Unanswered controls count as level 1, the workbook's starting value.</summary>
    private static readonly MaturityScore Unanswered = new(1, 1);

    public IEnumerable<ControlResult> Controls => Categories.SelectMany(category => category.Controls);

    /// <summary>Key measures below target. A single one is enough to fail, whatever the total.</summary>
    public IEnumerable<ControlResult> FailingKeyMeasures =>
        Controls.Where(result => result is { Control.KeyMeasure: true, MeetsTarget: false });

    public static AssessmentResult Calculate(CyFunCatalogue catalogue, Assessment assessment)
    {
        var categories = catalogue.Categories.Select(category => ScoreCategory(catalogue, category, assessment)).ToList();
        var controls = categories.SelectMany(category => category.Controls).ToList();
        var total = categories.Average(category => category.Score.Overall);
        var answered = controls.Count(control => control.Answer is not null);

        return new AssessmentResult(total, answered, controls.Count, categories, HasPassed(catalogue, controls, total));
    }

    private static CategoryResult ScoreCategory(CyFunCatalogue catalogue, CyFunCategory category, Assessment assessment)
    {
        var controls = category.Controls.Select(control => ScoreControl(catalogue, control, assessment)).ToList();
        var subcategories = controls
            .GroupBy(control => control.Control.Subcategory)
            .Select(group => MaturityScore.Average(group.Select(control => control.Score)));

        return new CategoryResult(category, MaturityScore.Average(subcategories), controls);
    }

    private static ControlResult ScoreControl(CyFunCatalogue catalogue, CyFunControl control, Assessment assessment)
    {
        var answer = assessment.FindAnswer(control.Code);
        var score = ScoreOf(answer, catalogue);
        return new ControlResult(control, answer, score, score.Overall >= catalogue.KeyMeasureTarget);
    }

    private static MaturityScore ScoreOf(ControlAnswer? answer, CyFunCatalogue catalogue) => answer switch
    {
        null => Unanswered,
        { IsApplicable: false } => new MaturityScore(catalogue.NotApplicableScore, catalogue.NotApplicableScore),
        _ => new MaturityScore(answer.Documentation!.Value, answer.Implementation!.Value),
    };

    private static bool HasPassed(CyFunCatalogue catalogue, List<ControlResult> controls, decimal total) =>
        controls.All(control => control.Answer is not null)
        && total >= catalogue.TotalTarget
        && controls.Where(control => control.Control.KeyMeasure).All(control => control.MeetsTarget);
}
