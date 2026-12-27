using Baken.Domain.Common;

namespace Baken.Domain.Suppliers;

/// <summary>How badly the company is hit when this supplier fails or is hacked.</summary>
public enum Criticality
{
    Low,
    Medium,
    High,
}

/// <summary>
/// A company we depend on. NIS2 makes a company responsible for the security of its
/// supply chain, so important suppliers are asked to fill in a questionnaire.
/// </summary>
public sealed class Supplier : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public string Service { get; private set; } = string.Empty;
    public string ContactEmail { get; private set; } = string.Empty;
    public Criticality Criticality { get; private set; }

    private Supplier()
    {
    }

    public static Supplier Register(Guid tenantId, string name, string service, string contactEmail, Criticality criticality) => new()
    {
        TenantId = tenantId,
        Name = Text.Require(name, "Enter the supplier's name."),
        Service = Text.Require(service, "Describe what the supplier delivers."),
        ContactEmail = EmailAddress.Parse(contactEmail),
        Criticality = criticality,
    };
}
