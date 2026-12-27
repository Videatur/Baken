namespace Baken.Domain.Incidents;

/// <summary>The criteria of the CCB's NIS2 notification guide (v1.3, section A.2).</summary>
public enum SignificanceCriterion
{
    MaliciousDisruption,
    ServiceUnavailable,
    FinancialLoss,
    TradeSecrets,
    DamageToOthers,
}

/// <summary>
/// Tells which criteria for a "significant" incident are met. One is enough to make the incident notifiable.
/// The result is advice: a person takes the decision, because the criteria also cover harm that is only likely.
/// </summary>
/// <remarks>
/// These are the general Belgian criteria. Cloud, DNS and other digital providers listed in
/// Implementing Regulation (EU) 2024/2690 have their own, stricter thresholds.
/// </remarks>
public static class SignificanceCheck
{
    private const int MinimumUsersPercent = 20;
    private const int MinimumUnavailableMinutes = 60;
    private const decimal MaximumLossThresholdEur = 250_000m;
    private const decimal TurnoverShare = 0.05m;

    public static IReadOnlyList<SignificanceCriterion> Evaluate(ImpactFacts facts, decimal annualTurnoverEur) =>
        FindCriteria(facts, annualTurnoverEur).ToList();

    /// <summary>EUR 250,000 or 5% of last year's turnover, whichever is lower.</summary>
    public static decimal FinancialLossThreshold(decimal annualTurnoverEur) =>
        // Without a known turnover only the fixed amount can be applied.
        annualTurnoverEur <= 0
            ? MaximumLossThresholdEur
            : Math.Min(MaximumLossThresholdEur, annualTurnoverEur * TurnoverShare);

    private static IEnumerable<SignificanceCriterion> FindCriteria(ImpactFacts facts, decimal annualTurnoverEur)
    {
        if (facts is { SuspectedMalicious: true, SevereOperationalDisruption: true })
        {
            yield return SignificanceCriterion.MaliciousDisruption;
        }

        if (IsServiceUnavailable(facts))
        {
            yield return SignificanceCriterion.ServiceUnavailable;
        }

        if (facts.FinancialLossEur > FinancialLossThreshold(annualTurnoverEur))
        {
            yield return SignificanceCriterion.FinancialLoss;
        }

        if (facts.TradeSecretsStolen)
        {
            yield return SignificanceCriterion.TradeSecrets;
        }

        if (facts.ConsiderableDamageToOthers)
        {
            yield return SignificanceCriterion.DamageToOthers;
        }
    }

    /// <summary>At least 20% of users for at least an hour. An unknown number of users counts as enough.</summary>
    private static bool IsServiceUnavailable(ImpactFacts facts) =>
        facts.UnavailableMinutes >= MinimumUnavailableMinutes
        && facts.UsersAffectedPercent is (null or >= MinimumUsersPercent);
}
