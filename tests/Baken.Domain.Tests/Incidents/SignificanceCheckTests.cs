using Baken.Domain.Incidents;

namespace Baken.Domain.Tests.Incidents;

public class SignificanceCheckTests
{
    private const decimal LargeTurnover = 50_000_000m;

    [Fact]
    public void Nothing_known_means_no_criterion_is_met() =>
        SignificanceCheck.Evaluate(ImpactFacts.Unknown, LargeTurnover).ShouldBeEmpty();

    [Theory]
    [InlineData(20, 60, true)]
    [InlineData(19, 60, false)]
    [InlineData(20, 59, false)]
    [InlineData(null, 60, true)]
    [InlineData(null, 0, false)]
    public void Unavailability_counts_from_a_fifth_of_the_users_for_an_hour(int? usersPercent, int minutes, bool expected)
    {
        var facts = new ImpactFacts { UsersAffectedPercent = usersPercent, UnavailableMinutes = minutes };

        SignificanceCheck.Evaluate(facts, LargeTurnover)
            .Contains(SignificanceCriterion.ServiceUnavailable).ShouldBe(expected);
    }

    [Theory]
    [InlineData(50_000_000, 250_000)] // 5% would be 2.5 million, so the fixed amount is lower
    [InlineData(2_000_000, 100_000)]
    [InlineData(0, 250_000)]
    public void Loss_threshold_is_the_lower_of_the_fixed_amount_and_the_turnover_share(int turnover, int expected) =>
        SignificanceCheck.FinancialLossThreshold(turnover).ShouldBe(expected);

    [Fact]
    public void A_loss_has_to_exceed_the_threshold()
    {
        var atThreshold = new ImpactFacts { FinancialLossEur = 100_000m };
        var aboveThreshold = new ImpactFacts { FinancialLossEur = 100_000.01m };

        SignificanceCheck.Evaluate(atThreshold, 2_000_000m).ShouldBeEmpty();
        SignificanceCheck.Evaluate(aboveThreshold, 2_000_000m).ShouldBe([SignificanceCriterion.FinancialLoss]);
    }

    [Fact]
    public void An_attack_only_counts_when_it_disrupts_operations()
    {
        var blocked = new ImpactFacts { SuspectedMalicious = true };
        var disruptive = blocked with { SevereOperationalDisruption = true };

        SignificanceCheck.Evaluate(blocked, LargeTurnover).ShouldBeEmpty();
        SignificanceCheck.Evaluate(disruptive, LargeTurnover).ShouldBe([SignificanceCriterion.MaliciousDisruption]);
    }
}
