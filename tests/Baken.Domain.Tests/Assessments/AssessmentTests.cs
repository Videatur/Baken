using Baken.Domain.Assessments;
using Baken.Domain.Common;
using Baken.Domain.Improvements;

namespace Baken.Domain.Tests.Assessments;

public class AssessmentTests
{
    private static readonly CyFunCatalogue Catalogue = CyFunCatalogue.Basic2025;
    private static readonly DateTimeOffset Now = new(2026, 9, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_basic_catalogue_has_the_official_number_of_controls()
    {
        Catalogue.Categories.Count.ShouldBe(17);
        Catalogue.Controls.Count().ShouldBe(34);
        Catalogue.Controls.Count(control => control.KeyMeasure).ShouldBe(13);
    }

    [Fact]
    public void Two_and_a_half_everywhere_passes_the_basic_level()
    {
        var result = Calculate(Answered(documentation: 2, implementation: 3));

        result.Total.ShouldBe(2.5m);
        result.Passes.ShouldBeTrue();
    }

    [Fact]
    public void One_weak_key_measure_fails_the_level_whatever_the_total()
    {
        var assessment = Answered(5, 5);
        Score(assessment, "PR.AA-03.2", 2, 2);

        var result = Calculate(assessment);

        result.Total.ShouldBeGreaterThan(4);
        result.Passes.ShouldBeFalse();
        result.FailingKeyMeasures.Single().Control.Code.ShouldBe("PR.AA-03.2");
    }

    [Fact]
    public void Scores_are_averaged_per_subcategory_and_then_per_category()
    {
        // PR.AA has subcategories 01, 03 (two controls), 05 (four controls) and 06.
        // Raising all of 05 to 5 lifts one subcategory out of four: (1 + 1 + 5 + 1) / 4.
        var assessment = Answered(1, 1);
        foreach (var code in new[] { "PR.AA-05.1", "PR.AA-05.2", "PR.AA-05.3", "PR.AA-05.4" })
        {
            Score(assessment, code, 5, 5);
        }

        var result = Calculate(assessment);

        result.Categories.Single(c => c.Category.Code == "PR.AA").Score.Overall.ShouldBe(2m);
        result.Total.ShouldBe((16 * 1m + 2m) / 17);
    }

    [Fact]
    public void A_control_that_does_not_apply_scores_exactly_the_target()
    {
        var assessment = Answered(1, 1);
        assessment.MarkNotApplicable(Catalogue.Find("GV.OC-03.1"), "No such obligations", "An", Now);

        var control = Calculate(assessment).Controls.Single(c => c.Control.Code == "GV.OC-03.1");

        control.Score.Overall.ShouldBe(2.5m);
        control.MeetsTarget.ShouldBeTrue();
    }

    [Fact]
    public void Not_applicable_needs_a_justification() =>
        Should.Throw<DomainException>(() =>
            Started().MarkNotApplicable(Catalogue.Find("GV.OC-03.1"), " ", "An", Now));

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Maturity_goes_from_one_to_five(int level) =>
        Should.Throw<DomainException>(() => Score(Started(), "GV.OC-03.1", level, 3));

    [Fact]
    public void An_unfinished_assessment_cannot_be_completed()
    {
        var assessment = Started();
        Score(assessment, "GV.OC-03.1", 3, 3);

        Should.Throw<DomainException>(() => assessment.Complete(Catalogue, Now))
            .Message.ShouldBe("33 controls still need an answer.");
    }

    [Fact]
    public void A_completed_assessment_is_frozen_and_seeds_the_next_one()
    {
        var first = Answered(3, 4);
        first.Complete(Catalogue, Now);
        Should.Throw<DomainException>(() => Score(first, "GV.OC-03.1", 5, 5));

        var second = Assessment.Start(first.TenantId, first, "An", Now.AddYears(1));
        Score(second, "GV.OC-03.1", 5, 5);

        second.Answers.Count.ShouldBe(34);
        first.FindAnswer("GV.OC-03.1")!.Documentation.ShouldBe(3);
    }

    [Fact]
    public void Gaps_become_actions_with_key_measures_first_and_without_duplicates()
    {
        var assessment = Answered(4, 4);
        Score(assessment, "GV.PO-01.1", 1, 1);
        Score(assessment, "PR.DS-11.1", 1, 2);
        Score(assessment, "PR.AT-01.1", 1, 2);
        var today = new DateOnly(2026, 9, 1);

        var actions = GapPlanner.Plan(assessment.TenantId, Calculate(assessment), new HashSet<string> { "PR.AT-01.1" }, today);

        actions.Select(action => (action.ControlCode, action.DueOn)).ShouldBe(
        [
            ("PR.DS-11.1", today.AddDays(30)),
            ("GV.PO-01.1", today.AddDays(90)),
        ]);
    }

    private static AssessmentResult Calculate(Assessment assessment) => AssessmentResult.Calculate(Catalogue, assessment);

    private static Assessment Started() => Assessment.Start(Guid.NewGuid(), previous: null, "An", Now);

    private static Assessment Answered(int documentation, int implementation)
    {
        var assessment = Started();
        foreach (var control in Catalogue.Controls)
        {
            Score(assessment, control.Code, documentation, implementation);
        }

        return assessment;
    }

    private static void Score(Assessment assessment, string code, int documentation, int implementation) =>
        assessment.Score(Catalogue.Find(code), documentation, implementation, notes: null, "An", Now);
}
