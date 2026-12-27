namespace Baken.Domain.Suppliers;

public enum RiskLevel
{
    /// <summary>No answers yet, so nothing sensible can be said.</summary>
    Unknown,
    Low,
    Medium,
    High,
}

/// <summary>
/// Combines how much we depend on a supplier with how well it answered.
/// A critical supplier needs better answers to end up in the same risk level.
/// </summary>
public static class SupplierRisk
{
    public static RiskLevel Assess(Criticality criticality, int? score) => score switch
    {
        null => RiskLevel.Unknown,
        _ when score >= LowRiskFrom(criticality) => RiskLevel.Low,
        _ when score >= MediumRiskFrom(criticality) => RiskLevel.Medium,
        _ => RiskLevel.High,
    };

    private static int LowRiskFrom(Criticality criticality) => criticality switch
    {
        Criticality.High => 85,
        Criticality.Medium => 70,
        _ => 50,
    };

    private static int MediumRiskFrom(Criticality criticality) => criticality switch
    {
        Criticality.High => 60,
        Criticality.Medium => 40,
        _ => 20,
    };
}
