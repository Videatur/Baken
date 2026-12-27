namespace Baken.Domain.Suppliers;

/// <param name="Weight">How much the answer counts: 3 for the measures that stop most attacks, 1 for the others.</param>
public sealed record SecurityQuestion(string Code, string Text, int Weight);

/// <summary>
/// The questions every supplier gets. They are kept few and plain on purpose:
/// a small IT partner has to be able to answer them in ten minutes.
/// </summary>
public static class SecurityQuestions
{
    public static readonly IReadOnlyList<SecurityQuestion> All =
    [
        new("mfa", "Is multi-factor authentication required for every remote access to our systems or data?", 3),
        new("incident-notice", "Will you tell us within 24 hours about a security incident that may affect us?", 3),
        new("patching", "Are critical security updates installed within 14 days?", 3),
        new("backups", "Do you keep offline or immutable backups, and test restoring them at least once a year?", 2),
        new("access-review", "Do you review at least once a year who has access to our systems or data?", 2),
        new("endpoint-protection", "Are all laptops and servers protected by centrally managed anti-malware or EDR software?", 2),
        new("certification", "Do you hold a valid ISO 27001 certificate or CyFun label for the service you deliver to us?", 1),
        new("training", "Do your employees follow security awareness training every year?", 1),
        new("subcontractors", "Do you demand the same security measures from your own subcontractors?", 1),
        new("eu-data", "Is our data stored and processed only within the European Economic Area?", 1),
    ];
}
