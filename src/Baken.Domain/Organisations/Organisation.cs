using Baken.Domain.Common;

namespace Baken.Domain.Organisations;

/// <summary>How the Belgian NIS2 law of 26 April 2024 classifies the company.</summary>
public enum EntityCategory
{
    /// <summary>Not in scope itself, but often asked for the same measures by its customers.</summary>
    OutOfScope,
    Important,
    Essential,
}

/// <summary>Language of the reminder e-mails.</summary>
public enum Language
{
    Dutch,
    French,
    English,
}

/// <summary>
/// The company using Baken. There is one per tenant; it holds the facts
/// that change which deadlines and thresholds apply.
/// </summary>
public sealed class Organisation : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public string EnterpriseNumber { get; private set; } = string.Empty;
    public EntityCategory Category { get; private set; }

    /// <summary>Trust service providers must send the full notification within 24 hours instead of 72.</summary>
    public bool IsTrustServiceProvider { get; private set; }

    /// <summary>Turnover of the last full financial year, used for the financial loss threshold.</summary>
    public decimal AnnualTurnoverEur { get; private set; }

    /// <summary>Who gets the deadline reminders.</summary>
    public string SecurityContactEmail { get; private set; } = string.Empty;

    public Language Language { get; private set; }

    private Organisation()
    {
    }

    public static Organisation Create(Guid tenantId, OrganisationProfile profile)
    {
        var organisation = new Organisation { TenantId = tenantId };
        organisation.Update(profile);
        return organisation;
    }

    public void Update(OrganisationProfile profile)
    {
        if (profile.AnnualTurnoverEur < 0)
        {
            throw new DomainException("Turnover can't be negative.");
        }

        Name = Text.Require(profile.Name, "Enter the company name.");
        EnterpriseNumber = Organisations.EnterpriseNumber.Parse(profile.EnterpriseNumber);
        SecurityContactEmail = EmailAddress.Parse(profile.SecurityContactEmail);
        Category = profile.Category;
        IsTrustServiceProvider = profile.IsTrustServiceProvider;
        AnnualTurnoverEur = profile.AnnualTurnoverEur;
        Language = profile.Language;
    }
}

/// <summary>The editable part of an <see cref="Organisation"/>.</summary>
public sealed record OrganisationProfile(
    string Name,
    string EnterpriseNumber,
    EntityCategory Category,
    bool IsTrustServiceProvider,
    decimal AnnualTurnoverEur,
    string SecurityContactEmail,
    Language Language);
