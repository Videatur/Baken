using Baken.Domain.Common;

namespace Baken.Domain.Incidents;

/// <summary>
/// What is known so far about the consequences of an incident. Everything is optional at first:
/// the picture gets clearer in the hours after detection and the facts are updated along the way.
/// </summary>
public sealed record ImpactFacts
{
    public static readonly ImpactFacts Unknown = new();

    /// <summary>An attacker is suspected, as opposed to a mistake or a hardware failure.</summary>
    public bool SuspectedMalicious { get; init; }

    /// <summary>The attack disrupts, or is likely to disrupt, operations severely.</summary>
    public bool SevereOperationalDisruption { get; init; }

    public bool PersonalDataInvolved { get; init; }

    /// <summary>Other EU member states may be affected. The early warning has to mention it.</summary>
    public bool CrossBorderImpact { get; init; }

    /// <summary>Share of users without access; null when it can't be determined.</summary>
    public int? UsersAffectedPercent { get; init; }

    /// <summary>How long the service was unavailable; zero when it never was.</summary>
    public int UnavailableMinutes { get; init; }

    /// <summary>Direct losses only: fines and normal operating costs don't count.</summary>
    public decimal FinancialLossEur { get; init; }

    public bool TradeSecretsStolen { get; init; }

    /// <summary>Injury, death, destroyed property or serious losses for other people or companies.</summary>
    public bool ConsiderableDamageToOthers { get; init; }

    public void EnsureValid()
    {
        if (UsersAffectedPercent is < 0 or > 100)
        {
            throw new DomainException("The share of affected users must be between 0 and 100%.");
        }

        if (UnavailableMinutes < 0 || FinancialLossEur < 0)
        {
            throw new DomainException("Duration and financial loss can't be negative.");
        }
    }
}
